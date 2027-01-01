using System.Net;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

public class AuthenticationTests(ApiFactory factory) : ApiTest(factory)
{
    private static object Credentials(string email, string password) => new { email, password };

    private async Task<(string Code, string Wrong)> RequestCode(string email)
    {
        await Anonymous.Post("api/auth/forgot-password", new { email }, HttpStatusCode.Accepted);
        var code = Factory.Emails.LastCodeFor(email);
        return (code, code == "000000" ? "111111" : "000000");
    }

    private Task Reset(string email, string code, string newPassword, HttpStatusCode expected)
        => Anonymous.Post("api/auth/reset-password", new { email, code, newPassword }, expected);

    [Fact]
    public async Task Sem_sessao_ou_com_cookie_adulterado_responde_401()
    {
        await Anonymous.Get("api/roles", HttpStatusCode.Unauthorized);
        var tampered = Admin.Clone();
        tampered.Cookie += "x";
        await tampered.Get("api/roles", HttpStatusCode.Unauthorized);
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
        await SignIn(user.Email, "Outra@Senha1");
    }

    [Fact]
    public async Task Verificar_o_codigo_nao_o_consome_e_os_erros_contam()
    {
        var user = await CreateUser();
        var (code, wrong) = await RequestCode(user.Email);
        Task Verify(string value, HttpStatusCode expected)
            => Anonymous.Post("api/auth/verify-reset-code", new { email = user.Email, code = value }, expected);

        await Verify(code, HttpStatusCode.NoContent);
        await Verify(code, HttpStatusCode.NoContent);
        for (var i = 0; i < 5; i++)
            await Verify(wrong, HttpStatusCode.BadRequest);

        await Verify(code, HttpStatusCode.BadRequest);
        await Reset(user.Email, code, "Outra@Senha1", HttpStatusCode.BadRequest);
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
    public async Task Perfil_altera_so_os_proprios_dados_basicos()
    {
        var user = await CreateUser();
        var profile = await user.Api.Get<ProfileResponse>("api/auth/profile");
        var change = new
        {
            FirstName = " Maria ", LastName = "Souza", Position = "Gerente", MobilePhone = "(11) 91234-5678",
            BirthDate = "1990-05-20", Cpf = "529.982.247-25", Email = "outro@exemplo.com", IsAdmin = true, profile.Version
        };

        await user.Api.Put("api/auth/profile", change, HttpStatusCode.NoContent);

        var me = await user.Api.Get<AuthUser>("api/auth/me");
        Assert.Equal("Maria Souza", me.FullName);
        Assert.Equal("Gerente", me.Position);
        Assert.Equal(user.Email, me.Email); // campos fora do perfil são ignorados
        var saved = await user.Api.Get<ProfileResponse>("api/auth/profile");
        Assert.Equal("(11) 91234-5678", saved.MobilePhone);
        Assert.Equal(new DateOnly(1990, 5, 20), saved.BirthDate);
        Assert.Equal("52998224725", saved.Cpf); // gravado só com os dígitos
        foreach (var (birthDate, cpf) in new[] { ("1990-05-20", "529.982.247-24"), ("1990-05-20", "111.111.111-11"),
                     ("2999-01-01", "529.982.247-25"), ("1899-12-31", "529.982.247-25") })
            await user.Api.Put("api/auth/profile",
                new { FirstName = "M", LastName = "S", Position = "G", BirthDate = birthDate, Cpf = cpf, saved.Version },
                HttpStatusCode.BadRequest);
        await user.Api.Put("api/auth/profile", change, HttpStatusCode.Conflict); // versão antiga
        await user.Api.Put("api/auth/profile",
            new { FirstName = "M", LastName = "S", Position = "G", MobilePhone = "123", saved.Version },
            HttpStatusCode.BadRequest);
        await Anonymous.Get("api/auth/profile", HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_revoga_a_sessao()
    {
        var user = await CreateUser();
        var copy = user.Api.Clone();

        await user.Api.Post("api/auth/logout", new { }, HttpStatusCode.NoContent);

        Assert.Null(user.Api.Cookie);
        await copy.Get("api/auth/me", HttpStatusCode.Unauthorized);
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
        var api = await SignIn(email, Password);
        var other = await SignIn(email, Password);

        await api.Get("api/roles", HttpStatusCode.Forbidden);
        var old = api.Clone();
        await api.Read(await api.Send(HttpMethod.Post, "api/auth/change-password", HttpStatusCode.OK,
            new ChangePasswordRequest { CurrentPassword = Password, NewPassword = "Definitiva@2" }));

        await old.Get("api/auth/me", HttpStatusCode.Unauthorized); // a sessão antiga é revogada
        await other.Get("api/auth/me", HttpStatusCode.Unauthorized);
        await api.Get("api/roles", HttpStatusCode.OK);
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
