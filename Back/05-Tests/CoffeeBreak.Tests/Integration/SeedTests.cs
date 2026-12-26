using CoffeeBreak.Domain.Model.DTO.Security.Access;
using CoffeeBreak.Domain.Model.DTO.Users.UserTeamsDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UserUnitsDTO;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Domain.Model.Seed;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

/// <summary>O que o banco recém-criado entrega.</summary>
public class SeedTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Admin_recebe_o_menu_completo()
    {
        var access = await Admin.Get<UserMenuResponse>("api/security/access");

        // Outros testes incluem recursos no mesmo banco: só os de sistema interessam.
        var system = access.Menu.Where(x => SystemCatalog.IsSystemResource(x.Id)).ToList();
        Assert.Equal(Menus.Resources.Count(x => x.IsMenu), system.Count);
        Assert.Equal(Menus.Modules.OrderBy(x => x.DisplayOrder).Select(x => x.Name), system.Select(x => x.Module).Distinct());
    }

    [Fact]
    public async Task Admin_nasce_na_unidade_e_no_time_iniciais()
    {
        var units = await Admin.All<UserUnitShort>("api/user-units");
        var teams = await Admin.All<UserTeamShort>("api/user-teams");

        Assert.Contains(units, x => x.UserId == ProtectedAccounts.AdminUserId && x.UnitId == ProtectedAccounts.DefaultUnitId);
        Assert.Contains(teams, x => x.UserId == ProtectedAccounts.AdminUserId && x.TeamId == ProtectedAccounts.DefaultTeamId);
    }
}
