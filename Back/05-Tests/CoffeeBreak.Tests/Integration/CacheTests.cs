using CoffeeBreak.Domain.Model.DTO.Security.TeamsDTO;
using CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UserTokensDTO;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

/// <summary>Quem leu antes (e tem o dado em cache) precisa ver o que outra pessoa gravou depois.</summary>
public class CacheTests(ApiFactory factory) : ApiTest(factory)
{
    private async Task<ApiClient> CreateOtherAdmin()
    {
        var email = $"{Unique("admin")}@exemplo.com";
        await Admin.Create("api/users", UserData(email, isAdmin: true, password: Password));
        return Anonymous.WithToken((await Anonymous.Login(email, Password)).AccessToken);
    }

    [Fact]
    public async Task Alteracao_de_um_usuario_aparece_para_os_outros()
    {
        var other = await CreateOtherAdmin();
        var unit = await CreateUnit();
        await Admin.All<UnitShort>("api/units");
        await Admin.Get<UnitResponse>($"api/units/{unit}");
        var name = Unique("novo");

        await other.Put($"api/units/{unit}", new { name, version = await Admin.Version($"api/units/{unit}") });

        Assert.Equal(name, (await Admin.Get<UnitResponse>($"api/units/{unit}")).Name);
        Assert.Contains(await Admin.All<UnitShort>("api/units"), x => x.Id == unit && x.Name == name);
    }

    [Fact]
    public async Task Inclusao_e_exclusao_de_um_usuario_aparecem_para_os_outros()
    {
        var other = await CreateOtherAdmin();
        await CreateUnit();
        await Admin.All<UnitShort>("api/units");

        var unit = await other.Create("api/units", new { name = Unique("unidade") });
        Assert.Contains(await Admin.All<UnitShort>("api/units"), x => x.Id == unit);

        await other.Delete($"api/units/{unit}");
        Assert.DoesNotContain(await Admin.All<UnitShort>("api/units"), x => x.Id == unit);
    }

    [Fact]
    public async Task Alteracao_aparece_nas_entidades_relacionadas()
    {
        var unit = await CreateUnit();
        var team = await CreateTeam(unit);
        await Admin.Get<TeamResponse>($"api/teams/{team}");
        var name = Unique("novo");

        await Admin.Put($"api/units/{unit}", new { name, version = await Admin.Version($"api/units/{unit}") });

        Assert.Equal(name, (await Admin.Get<TeamResponse>($"api/teams/{team}")).UnitName);
    }

    [Fact]
    public async Task Login_e_logout_atualizam_tokens_e_usuarios()
    {
        var user = await CreateUser();
        await Admin.All<UserTokenShort>("api/user-tokens");
        var before = await Admin.Get<UserResponse>($"api/users/{user.Id}");

        var login = await Anonymous.Login(user.Email, Password);

        Assert.True((await Admin.Get<UserResponse>($"api/users/{user.Id}")).LastLoginAt > before.LastLoginAt);
        var tokens = (await Admin.All<UserTokenShort>("api/user-tokens")).Where(x => x.UserId == user.Id).ToList();
        Assert.Equal(2, tokens.Count);

        await Anonymous.Post("api/auth/logout", new { refreshToken = login.RefreshToken }, System.Net.HttpStatusCode.NoContent);

        Assert.Contains(await Admin.All<UserTokenShort>("api/user-tokens"), x => x.UserId == user.Id && x.RevokedAt != null);
    }
}
