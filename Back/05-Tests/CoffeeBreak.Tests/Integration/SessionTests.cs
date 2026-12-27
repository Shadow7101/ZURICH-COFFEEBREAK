using System.Net;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;
using CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

public class SessionTests(ApiFactory factory) : ApiTest(factory)
{
    private const HttpStatusCode Denied = HttpStatusCode.Unauthorized;

    private static LoginRequest Credentials(string email, string password) => new() { Email = email, Password = password };

    private Task Block(ApiClient api, Guid id, HttpStatusCode expected = HttpStatusCode.NoContent)
        => api.Post($"api/users/{id}/block", new { }, expected);

    private Task Unblock(ApiClient api, Guid id, HttpStatusCode expected = HttpStatusCode.NoContent)
        => api.Post($"api/users/{id}/unblock", new { }, expected);

    [Fact]
    public async Task Senha_trocada_pelo_administrador_encerra_as_sessoes()
    {
        var user = await CreateUser();

        await Admin.Put($"api/users/{user.Id}", await Versioned(UserData(user.Email, password: "Outra@Senha123"), user.Id));

        await user.Api.Get("api/auth/me", Denied);
        await SignIn(user.Email, "Outra@Senha123");
    }

    [Fact]
    public async Task Alterar_o_cadastro_sem_trocar_a_senha_mantem_a_sessao()
    {
        var user = await CreateUser();

        await Admin.Put($"api/users/{user.Id}", await Versioned(UserData(user.Email), user.Id));

        await user.Api.Get("api/auth/me", HttpStatusCode.OK);
    }

    [Fact]
    public async Task Bloqueio_encerra_as_sessoes_e_o_desbloqueio_exige_novo_login()
    {
        var user = await CreateUser();

        await Block(Admin, user.Id);

        Assert.False((await Admin.Get<UserResponse>($"api/users/{user.Id}")).IsActive);
        await user.Api.Get("api/auth/me", Denied);
        await Anonymous.Post("api/auth/login", Credentials(user.Email, Password), Denied);

        await Unblock(Admin, user.Id);

        Assert.True((await Admin.Get<UserResponse>($"api/users/{user.Id}")).IsActive);
        await user.Api.Get("api/auth/me", Denied);
        await SignIn(user.Email, Password);
    }

    [Fact]
    public async Task Desbloqueio_libera_o_bloqueio_por_tentativas()
    {
        var user = await CreateUser();
        for (var i = 0; i < 5; i++)
            await Anonymous.Post("api/auth/login", Credentials(user.Email, "errada"), Denied);
        await Anonymous.Post("api/auth/login", Credentials(user.Email, Password), Denied);

        await Unblock(Admin, user.Id);

        await SignIn(user.Email, Password);
    }

    [Fact]
    public async Task Admin_e_a_propria_conta_nao_sao_bloqueados()
    {
        var email = $"{Unique("adm")}@exemplo.com";
        var id = await Admin.Create("api/users", UserData(email, isAdmin: true, password: Password));
        var api = await SignIn(email, Password);

        await Block(api, id, HttpStatusCode.BadRequest);
        await Block(api, ProtectedAccounts.AdminUserId, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Bloquear_exige_privilegio_alcance_e_direitos_suficientes()
    {
        var unit = await CreateUnit();
        var role = await CreateRole();
        var actor = await CreateUser(unit, roleId: role);
        var colleague = await CreateUser(unit);
        var outsider = await CreateUser(await CreateUnit());

        await Block(actor.Api, colleague.Id, HttpStatusCode.Forbidden); // sem privilégio
        await Grant(role, ResourceKeys.Users, ScopeIds.Unit, SecurityActionIds.Update);

        await Block(actor.Api, outsider.Id, HttpStatusCode.Forbidden); // fora do alcance
        await Block(actor.Api, ProtectedAccounts.AdminUserId, HttpStatusCode.Forbidden);
        await Block(actor.Api, colleague.Id);

        var strong = await CreateRole();
        await Grant(strong, ResourceKeys.Users, ScopeIds.Tenant, SecurityActionIds.Update);
        await Admin.Create<object>("api/user-roles", new { userId = colleague.Id, roleId = strong });
        await Unblock(actor.Api, colleague.Id, HttpStatusCode.Forbidden); // o alvo passou a ter mais direitos
    }
}
