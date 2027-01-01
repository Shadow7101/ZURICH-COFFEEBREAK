using System.Net;
using CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;
using CoffeeBreak.Persistence;
using CoffeeBreak.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CoffeeBreak.Tests.Integration;

public class UserEmailTests(ApiFactory factory) : ApiTest(factory)
{
    private Task<UserResponse> Read(Guid id) => Admin.Get<UserResponse>($"api/users/{id}");

    [Fact]
    public async Task O_email_nao_pode_ser_alterado()
    {
        var user = await CreateUser();
        var request = UserData($"{Unique("novo")}@exemplo.com");
        request.Position = "Supervisor";

        await Admin.Put($"api/users/{user.Id}", await Versioned(request, user.Id), HttpStatusCode.BadRequest);

        var saved = await Read(user.Id);
        Assert.Equal(user.Email, saved.Email);
        Assert.Equal("Teste", saved.Position);
    }

    [Fact]
    public async Task Maiusculas_no_envio_nao_mudam_o_email_gravado()
    {
        var user = await CreateUser();

        await Admin.Put($"api/users/{user.Id}", await Versioned(UserData(user.Email.ToUpperInvariant()), user.Id));

        Assert.Equal(user.Email, (await Read(user.Id)).Email);
    }

    [Fact]
    public async Task O_contexto_tambem_recusa_alterar_o_email()
    {
        var user = await CreateUser();
        using var scope = Factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entity = await database.Users.SingleAsync(x => x.Id == user.Id);

        entity.Email = "outro@exemplo.com";

        await Assert.ThrowsAsync<InvalidOperationException>(() => database.SaveChangesAsync());
    }

    [Fact]
    public async Task O_email_e_unico()
    {
        var user = await CreateUser();

        await Admin.Post("api/users", UserData(user.Email, password: Password), HttpStatusCode.BadRequest);
    }
}
