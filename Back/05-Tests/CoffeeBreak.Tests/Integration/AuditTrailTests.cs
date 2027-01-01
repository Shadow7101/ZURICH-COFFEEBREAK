using System.Net;
using System.Text.RegularExpressions;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;
using CoffeeBreak.Persistence;
using CoffeeBreak.Persistence.Auditing;
using CoffeeBreak.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoffeeBreak.Tests.Integration;

public class AuditTrailTests(ApiFactory factory) : ApiTest(factory)
{
    private Task<List<ChangeHistoryItem>> History(Guid id) => Admin.Get<List<ChangeHistoryItem>>($"api/users/{id}/history");

    private async Task WithDatabase(Func<AppDbContext, Task> action)
    {
        using var scope = Factory.Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    [Fact]
    public async Task Alteracao_guarda_o_antes_o_depois_quem_e_quando()
    {
        var user = await CreateUser();
        Assert.Empty(await History(user.Id));
        var request = UserData(user.Email);

        request.Position = "Supervisor";
        await Admin.Put($"api/users/{user.Id}", await Versioned(request, user.Id));
        request.LastName = "Santos";
        request.Cpf = "529.982.247-25";
        await Admin.Put($"api/users/{user.Id}", await Versioned(request, user.Id));

        var history = await History(user.Id);
        Assert.Equal([3, 2], history.Select(x => x.Version));
        Assert.Equal(["position"], history[1].ChangedFields);
        Assert.Equal("Teste", history[1].PreviousData.GetProperty("position").GetString());
        Assert.Equal("Supervisor", history[1].NewData.GetProperty("position").GetString());
        Assert.Equal(["lastName", "cpf"], history[0].ChangedFields);
        Assert.Equal("52998224725", history[0].NewData.GetProperty("cpf").GetString());
        Assert.All(history, x => Assert.False(string.IsNullOrEmpty(x.ChangedByName)));
        Assert.All(history, x => Assert.True(x.ChangedAt > DateTime.UtcNow.AddMinutes(-5)));
        // Só os campos monitorados são copiados: nada de senha ou e-mail.
        Assert.Equal(6, history[0].PreviousData.EnumerateObject().Count());
    }

    [Fact]
    public async Task Sem_mudanca_em_campo_monitorado_nao_ha_historico()
    {
        var user = await CreateUser();
        var request = UserData(user.Email);

        await Admin.Put($"api/users/{user.Id}", await Versioned(request, user.Id));
        request.MobilePhone = "";
        await Admin.Put($"api/users/{user.Id}", await Versioned(request, user.Id));
        await Admin.Post($"api/users/{user.Id}/block", null, HttpStatusCode.NoContent);

        Assert.Empty(await History(user.Id));
    }

    [Fact]
    public async Task O_perfil_tambem_registra_e_o_autor_e_o_proprio_usuario()
    {
        var user = await CreateUser();
        var profile = await user.Api.Get<ProfileResponse>("api/auth/profile");

        await user.Api.Put("api/auth/profile", new
        {
            profile.FirstName, profile.LastName, Position = "Gerente", BirthDate = "1990-05-20", profile.Version
        });

        var entry = Assert.Single(await History(user.Id));
        Assert.Equal(user.Id, entry.ChangedById);
        Assert.Equal(["birthDate", "position"], entry.ChangedFields);
    }

    [Fact]
    public async Task Gravacao_direta_pelo_contexto_tambem_registra()
    {
        var user = await CreateUser();

        await WithDatabase(async database =>
        {
            // Anexada e marcada inteira como alterada, sem comparar com o lido: o anterior vem do banco.
            var detached = await database.Users.AsNoTracking().SingleAsync(x => x.Id == user.Id);
            detached.Position = "Direto";
            detached.UpdatedById = user.Id;
            detached.UpdatedAt = DateTime.UtcNow;
            database.Users.Update(detached);
            await database.SaveChangesAsync();
        });

        var entry = Assert.Single(await History(user.Id));
        Assert.Equal("Teste", entry.PreviousData.GetProperty("position").GetString());
    }

    [Fact]
    public async Task Sem_autor_nada_e_gravado()
    {
        var user = await CreateUser();

        await WithDatabase(async database =>
        {
            var entity = await database.Users.SingleAsync(x => x.Id == user.Id);
            entity.Position = "Anônimo";
            await Assert.ThrowsAsync<InvalidOperationException>(() => database.SaveChangesAsync());
        });

        await WithDatabase(async database =>
            Assert.Equal("Teste", (await database.Users.SingleAsync(x => x.Id == user.Id)).Position));
        Assert.Empty(await History(user.Id));
    }

    [Fact]
    public async Task Conflito_de_versao_desfaz_a_alteracao_e_o_historico_juntos()
    {
        var user = await CreateUser();

        await WithDatabase(async first =>
        {
            var stale = await first.Users.SingleAsync(x => x.Id == user.Id);
            await WithDatabase(async second =>
            {
                var entity = await second.Users.SingleAsync(x => x.Id == user.Id);
                entity.Position = "Primeiro";
                entity.UpdatedById = user.Id;
                entity.UpdatedAt = DateTime.UtcNow;
                await second.SaveChangesAsync();
            });
            stale.Position = "Segundo";
            stale.UpdatedById = user.Id;
            stale.UpdatedAt = DateTime.UtcNow.AddSeconds(1);
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => first.SaveChangesAsync());
        });

        var entry = Assert.Single(await History(user.Id));
        Assert.Equal("Primeiro", entry.NewData.GetProperty("position").GetString());
    }

    [Fact]
    public async Task O_historico_nao_se_altera_nem_se_exclui()
    {
        var user = await CreateUser();
        var request = UserData(user.Email);
        request.Position = "Novo";
        await Admin.Put($"api/users/{user.Id}", await Versioned(request, user.Id));

        await WithDatabase(async database =>
        {
            var entry = await database.UserHistory.SingleAsync(x => x.RecordId == user.Id);
            entry.NewData = "{}";
            await Assert.ThrowsAsync<InvalidOperationException>(() => database.SaveChangesAsync());
        });
        // Fora da aplicação, o trigger do banco recusa.
        await WithDatabase(async database =>
        {
            await Assert.ThrowsAnyAsync<Exception>(() => database.UserHistory.Where(x => x.RecordId == user.Id).ExecuteDeleteAsync());
            await Assert.ThrowsAnyAsync<Exception>(() => database.UserHistory.Where(x => x.RecordId == user.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.NewData, "{}")));
        });

        Assert.Single(await History(user.Id));
    }

    [Fact]
    public async Task Ver_o_historico_segue_a_permissao_de_ver_o_usuario()
    {
        var other = await CreateUser();
        var user = await CreateUser();

        await user.Api.Get($"api/users/{other.Id}/history", HttpStatusCode.Forbidden);
        await Anonymous.Get($"api/users/{other.Id}/history", HttpStatusCode.Unauthorized);
    }

    /// <summary>ExecuteUpdate não passa pelo SaveChanges: não pode tocar em campo monitorado.</summary>
    [Fact]
    public void Nenhum_ExecuteUpdate_altera_campo_monitorado()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !Directory.Exists(Path.Combine(folder.FullName, "04-Data")))
            folder = folder.Parent;
        var monitored = AuditRules.All.SelectMany(x => x.Properties).Distinct();
        var pattern = new Regex($@"SetProperty\(\s*\w+\s*=>\s*\w+\.({string.Join('|', monitored)})\b");

        var offenders = new[] { "02-Application", "04-Data" }
            .SelectMany(x => Directory.EnumerateFiles(Path.Combine(folder!.FullName, x), "*.cs", SearchOption.AllDirectories))
            .Where(x => pattern.IsMatch(File.ReadAllText(x)));

        Assert.Empty(offenders);
    }
}
