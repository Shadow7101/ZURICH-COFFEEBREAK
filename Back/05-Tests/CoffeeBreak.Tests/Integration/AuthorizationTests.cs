using System.Net;
using CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

public class AuthorizationTests(ApiFactory factory) : ApiTest(factory)
{
    private static readonly int[] AllActions =
        [SecurityActionIds.List, SecurityActionIds.Read, SecurityActionIds.Create, SecurityActionIds.Update, SecurityActionIds.Delete];

    private record Organization(Guid UnitB, Guid TeamB, Guid Role, TestUser Actor, TestUser Peer, TestUser SameUnit, TestUser Outsider);

    /// <summary>Ator e colega na equipe A; um terceiro em outra equipe da mesma unidade; um quarto em outra unidade.</summary>
    private async Task<Organization> CreateOrganization()
    {
        var unitA = await CreateUnit();
        var unitB = await CreateUnit();
        var teamA = await CreateTeam(unitA);
        var otherTeamOfA = await CreateTeam(unitA);
        var teamB = await CreateTeam(unitB);
        var role = await CreateRole();

        return new Organization(unitB, teamB, role,
            Actor: await CreateUser(unitA, teamA, role),
            Peer: await CreateUser(unitA, teamA),
            SameUnit: await CreateUser(unitA, otherTeamOfA),
            Outsider: await CreateUser(unitB, teamB));
    }

    [Fact]
    public async Task Sem_privilegio_tudo_e_negado()
    {
        var user = await CreateUser();

        foreach (var url in CoffeeBreak.Domain.Model.Seed.Menus.Resources.Select(r => r.Url).Except(["/tenants", "/events"])) // ainda sem endpoint
            await user.Api.Get($"api{url}", HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(ScopeIds.Own, false, false, false)]
    [InlineData(ScopeIds.Team, true, false, false)]
    [InlineData(ScopeIds.Unit, true, true, false)]
    [InlineData(ScopeIds.Tenant, true, true, true)]
    public async Task Escopo_limita_os_usuarios_visiveis(int scope, bool seesPeer, bool seesSameUnit, bool seesOutsider)
    {
        var org = await CreateOrganization();
        await Grant(org.Role, ResourceKeys.Users, scope, SecurityActionIds.List, SecurityActionIds.Read);

        var visible = (await org.Actor.Api.All<UserShort>("api/users")).Select(x => x.Id).ToHashSet();

        Assert.Contains(org.Actor.Id, visible);
        Assert.Equal(seesPeer, visible.Contains(org.Peer.Id));
        Assert.Equal(seesSameUnit, visible.Contains(org.SameUnit.Id));
        Assert.Equal(seesOutsider, visible.Contains(org.Outsider.Id));
        await org.Actor.Api.Get($"api/users/{org.Outsider.Id}", seesOutsider ? HttpStatusCode.OK : HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Alteracao_respeita_o_escopo()
    {
        var org = await CreateOrganization();
        await Grant(org.Role, ResourceKeys.Users, ScopeIds.Team, SecurityActionIds.Update);

        await org.Actor.Api.Put($"api/users/{org.Peer.Id}", await Versioned(UserData(org.Peer.Email), org.Peer.Id));
        await org.Actor.Api.Put($"api/users/{org.Outsider.Id}", await Versioned(UserData(org.Outsider.Email), org.Outsider.Id), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Revogar_o_privilegio_vale_na_chamada_seguinte()
    {
        var org = await CreateOrganization();
        var privileges = await Grant(org.Role, ResourceKeys.Users, ScopeIds.Team, SecurityActionIds.List);
        await org.Actor.Api.Get("api/users", HttpStatusCode.OK);

        await Admin.Delete($"api/privileges/{privileges[0]}");

        await org.Actor.Api.Get("api/users", HttpStatusCode.Forbidden);
    }

    /// <summary>Mesmo com todas as ações no escopo Team, o gestor não pode ampliar o próprio acesso.</summary>
    [Fact]
    public async Task Nao_e_possivel_escalar_privilegios()
    {
        var org = await CreateOrganization();
        var privileges = new Dictionary<string, List<Guid>>();
        foreach (var url in CoffeeBreak.Domain.Model.Seed.Menus.Resources.Select(r => r.Url).Where(u => u != ResourceKeys.SecurityActions))
            privileges[url] = await Grant(org.Role, url, ScopeIds.Team, AllActions);

        var api = org.Actor.Api;
        var me = org.Actor.Id;

        // tornar-se administrador
        await api.Post("api/user-roles", new { userId = me, roleId = ProtectedAccounts.AdministratorRoleId }, HttpStatusCode.Forbidden);
        await api.Put($"api/users/{me}", await Versioned(UserData(org.Actor.Email, isAdmin: true), me), HttpStatusCode.Forbidden);

        // conceder a si mesmo o que não tem
        await api.Post("api/privileges",
            new { roleId = org.Role, resourceId = ResourceId(ResourceKeys.SecurityActions), securityActionId = SecurityActionIds.List, scopeId = ScopeIds.Own },
            HttpStatusCode.Forbidden);
        await api.Put($"api/privileges/{privileges[ResourceKeys.Roles][0]}",
            new { roleId = org.Role, resourceId = ResourceId(ResourceKeys.Roles), securityActionId = SecurityActionIds.List, scopeId = ScopeIds.Tenant, version = await Admin.Version($"api/privileges/{privileges[ResourceKeys.Roles][0]}") },
            HttpStatusCode.Forbidden);

        // entrar em outra unidade ou equipe
        await api.Post("api/user-units", new { userId = me, unitId = org.UnitB }, HttpStatusCode.Forbidden);
        await api.Post("api/user-teams", new { userId = me, teamId = org.TeamB }, HttpStatusCode.Forbidden);

        // operações exclusivas do Administrador
        await api.Post("api/roles", new { name = Unique("sistema"), isSystem = true }, HttpStatusCode.Forbidden);
        await api.Post("api/scopes", new { name = "Novo" }, HttpStatusCode.Forbidden);
        await api.Delete($"api/resources/{ResourceId(ResourceKeys.Users)}", HttpStatusCode.Forbidden);

        // mexer na conta Admin
        await api.Put($"api/users/{ProtectedAccounts.AdminUserId}",
            await Versioned(UserData(ProtectedAccounts.AdminEmail, password: "Tomada@123"), ProtectedAccounts.AdminUserId), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Nao_e_possivel_tomar_uma_conta_com_mais_direitos()
    {
        var org = await CreateOrganization();
        await Grant(org.Role, ResourceKeys.Users, ScopeIds.Team, SecurityActionIds.Update, SecurityActionIds.Delete);
        var strong = await CreateRole();
        await Grant(strong, ResourceKeys.Users, ScopeIds.Tenant, SecurityActionIds.Update);
        await Admin.Create<object>("api/user-roles", new { userId = org.Peer.Id, roleId = strong });

        await org.Actor.Api.Put($"api/users/{org.Peer.Id}", await Versioned(UserData(org.Peer.Email, password: "Tomada@123"), org.Peer.Id), HttpStatusCode.Forbidden);
        await org.Actor.Api.Delete($"api/users/{org.Peer.Id}", HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Token_de_usuario_excluido_e_recusado()
    {
        var role = await CreateRole();
        await Grant(role, ResourceKeys.Units, ScopeIds.Tenant, SecurityActionIds.List);
        var user = await CreateUser(roleId: role);
        await user.Api.Get("api/units", HttpStatusCode.OK);

        await Admin.Delete($"api/users/{user.Id}");

        await user.Api.Get("api/units", HttpStatusCode.Unauthorized); // recusado já na autenticação
    }
}
