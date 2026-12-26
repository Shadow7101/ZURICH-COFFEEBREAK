using System.Net;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

public class AuthenticationTests(ApiFactory factory) : ApiTest(factory)
{
    private static object Credentials(string email, string password) => new { email, password };
    private static object Refresh(string refreshToken) => new { refreshToken };

    private async Task<(string Code, string Wrong)> RequestCode(string email)
    {
        await Anonymous.Post("api/auth/forgot-password", new { email }, HttpStatusCode.Accepted);
        var code = Factory.Emails.LastCodeFor(email);
        return (code, code == "000000" ? "111111" : "000000");
    }

    private Task Reset(string email, string code, string newPassword, HttpStatusCode expected)
        => Anonymous.Post("api/auth/reset-password", new { email, code, newPassword }, expected);

    [Fact]
    public async Task Sem_token_ou_com_token_adulterado_responde_401()
    {
        await Anonymous.Get("api/roles", HttpStatusCode.Unauthorized);
        await Anonymous.WithToken(Factory.AdminToken + "x").Get("api/roles", HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_devolve_o_usuario_logado()
        => Assert.Equal(ProtectedAccounts.AdminEmail, (await Admin.Get<AuthUser>("api/auth/me")).Email);

    [Fact]
    public async Task Recuperacao_nao_revela_se_o_email_existe()
    {
        const string email = "ninguem@exemplo.com";

        await Anonymous.Post("api/auth/forgot-password", new { email }, HttpStatusCode.Accepted);

        Assert.Equal(0, Factory.Emails.CountFor(email));
    }

    [Fact]
    public async Task Codigo_de_recuperacao_vale_uma_vez()
    {
        var user = await CreateUser();
        var (code, wrong) = await RequestCode(user.Email);

        await Reset(user.Email, wrong, "Outra@Senha1", HttpStatusCode.BadRequest);
        await Reset(user.Email, code, "fraca", HttpStatusCode.BadRequest);
        await Reset(user.Email, code, "Outra@Senha1", HttpStatusCode.NoContent);
        await Reset(user.Email, code, "Outra@Senha2", HttpStatusCode.BadRequest);

        await user.Api.Get("api/auth/me", HttpStatusCode.Unauthorized); // sessões anteriores caem
        await Anonymous.Login(user.Email, "Outra@Senha1");
    }

    [Fact]
    public async Task Cinco_erros_invalidam_o_codigo_de_recuperacao()
    {
        var user = await CreateUser();
        var (code, wrong) = await RequestCode(user.Email);

        for (var i = 0; i < 5; i++)
            await Reset(user.Email, wrong, "Outra@Senha1", HttpStatusCode.BadRequest);

        await Reset(user.Email, code, "Outra@Senha1", HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Refresh_rotaciona_e_o_reuso_encerra_as_sessoes()
    {
        var user = await CreateUser();
        var login = await Anonymous.Login(user.Email, Password);

        var rotated = await Anonymous.Read(await Anonymous.Send(HttpMethod.Post, "api/auth/refresh", HttpStatusCode.OK, Refresh(login.RefreshToken)));
        Assert.NotEqual(login.RefreshToken, rotated.RefreshToken);

        await Anonymous.Post("api/auth/refresh", Refresh(login.RefreshToken), HttpStatusCode.Unauthorized);
        await Anonymous.Post("api/auth/refresh", Refresh(rotated.RefreshToken), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_revoga_o_refresh_token()
    {
        var user = await CreateUser();
        var login = await Anonymous.Login(user.Email, Password);

        await Anonymous.Post("api/auth/logout", Refresh(login.RefreshToken), HttpStatusCode.NoContent);

        await Anonymous.Post("api/auth/refresh", Refresh(login.RefreshToken), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Cinco_senhas_erradas_bloqueiam_a_conta()
    {
        var user = await CreateUser();

        for (var i = 0; i < 5; i++)
            await Anonymous.Post("api/auth/login", Credentials(user.Email, "errada"), HttpStatusCode.Unauthorized);

        await Anonymous.Post("api/auth/login", Credentials(user.Email, Password), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Senha_temporaria_so_permite_trocar_a_senha()
    {
        var email = $"{Unique("temp")}@exemplo.com";
        await Admin.Create("api/users", UserData(email, isAdmin: true, password: Password, mustChange: true));
        var login = await Anonymous.Login(email, Password);
        var api = Anonymous.WithToken(login.AccessToken);

        await api.Get("api/roles", HttpStatusCode.Forbidden);
        var changed = await api.Read(await api.Send(HttpMethod.Post, "api/auth/change-password", HttpStatusCode.OK,
            new ChangePasswordRequest { CurrentPassword = Password, NewPassword = "Definitiva@2" }));

        await api.Get("api/auth/me", HttpStatusCode.Unauthorized); // o token antigo é revogado
        await Anonymous.Post("api/auth/refresh", Refresh(login.RefreshToken), HttpStatusCode.Unauthorized);
        await Anonymous.WithToken(changed.AccessToken).Get("api/roles", HttpStatusCode.OK);
    }

    [Fact]
    public async Task Usuario_excluido_perde_o_acesso_na_hora()
    {
        var user = await CreateUser();

        await Admin.Delete($"api/users/{user.Id}");

        await user.Api.Get("api/auth/me", HttpStatusCode.Unauthorized);
        await Anonymous.Post("api/auth/login", Credentials(user.Email, Password), HttpStatusCode.Unauthorized);
    }
}
