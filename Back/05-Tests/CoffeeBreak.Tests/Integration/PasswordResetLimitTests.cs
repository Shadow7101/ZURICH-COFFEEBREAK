using System.Net;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Persistence;
using CoffeeBreak.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoffeeBreak.Tests.Integration;

/// <summary>Limites da recuperação de senha por conta, contra a adivinhação do código.</summary>
public class PasswordResetLimitTests(ApiFactory factory) : ApiTest(factory)
{
    private Task Request(string email) => Anonymous.Post("api/auth/forgot-password", new { email }, HttpStatusCode.Accepted);

    private Task Verify(string email, string code, HttpStatusCode expected)
        => Anonymous.Post("api/auth/verify-reset-code", new { email, code }, expected);

    private static string Wrong(string code) => code == "000000" ? "111111" : "000000";

    private async Task<T> Database<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = Factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private static IQueryable<UserToken> Codes(AppDbContext context, Guid userId)
        => context.UserTokens.Where(x => x.UserId == userId && x.Type == UserTokenType.PasswordReset);

    /// <summary>Como se os pedidos anteriores tivessem sido feitos duas horas antes.</summary>
    private Task<int> Age(Guid userId)
        => Database(async context =>
        {
            foreach (var token in await Codes(context, userId).ToListAsync())
                token.CreatedAt = token.CreatedAt.AddHours(-2);
            return await context.SaveChangesAsync();
        });

    [Fact]
    public async Task Tres_codigos_por_hora_e_o_ultimo_continua_valendo()
    {
        var user = await CreateUser();
        for (var i = 0; i < 3; i++)
            await Request(user.Email);
        var code = Factory.Emails.LastCodeFor(user.Email);

        await Request(user.Email); // aceito, mas sem código novo

        Assert.Equal(3, Factory.Emails.CountFor(user.Email));
        await Verify(user.Email, code, HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Dez_codigos_por_dia()
    {
        var user = await CreateUser();
        for (var i = 0; i < 10; i++)
        {
            await Request(user.Email);
            await Age(user.Id); // o limite por hora não interfere; a data segue dentro do dia
        }

        await Request(user.Email);

        Assert.Equal(10, Factory.Emails.CountFor(user.Email));
    }

    [Fact]
    public async Task Palpites_simultaneos_nao_passam_do_limite()
    {
        var user = await CreateUser();
        await Request(user.Email);
        var code = Factory.Emails.LastCodeFor(user.Email);
        await Anonymous.InitializeCsrf();

        await Task.WhenAll(Enumerable.Range(0, 30).Select(_ => Anonymous.SendRaw(HttpMethod.Post,
            "api/auth/verify-reset-code", new { email = user.Email, code = Wrong(code) })));

        Assert.Equal(5, await Database(context => Codes(context, user.Id).Select(x => x.FailedAttempts).SingleAsync()));
        await Verify(user.Email, code, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Codigo_anterior_nao_volta_a_valer()
    {
        var user = await CreateUser();
        await Request(user.Email);
        var older = Factory.Emails.LastCodeFor(user.Email);
        await Age(user.Id);
        await Request(user.Email);
        var latest = Factory.Emails.LastCodeFor(user.Email);
        // Dois pedidos simultâneos poderiam deixar mais de um código sem revogar.
        await Database(context => Codes(context, user.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, (DateTime?)null)));

        for (var i = 0; i < 5; i++)
            await Verify(user.Email, Wrong(latest), HttpStatusCode.BadRequest);

        if (older != latest)
            await Verify(user.Email, older, HttpStatusCode.BadRequest);
    }
}
