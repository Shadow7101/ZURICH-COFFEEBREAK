using CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

public class RolePrivilegeTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task O_perfil_devolve_as_permissoes_e_a_versao_para_alterar_o_escopo()
    {
        var roleId = await CreateRole();
        var id = (await Grant(roleId, ResourceKeys.Units, ScopeIds.Own, SecurityActionIds.List)).Single();

        var granted = Assert.Single((await Admin.Get<RoleResponse>($"api/roles/{roleId}")).Privileges);
        Assert.Equal((id, ResourceId(ResourceKeys.Units), SecurityActionIds.List, ScopeIds.Own),
            (granted.Id, granted.ResourceId, granted.SecurityActionId, granted.ScopeId));

        await Admin.Put($"api/privileges/{id}", new
        {
            roleId,
            resourceId = granted.ResourceId,
            securityActionId = granted.SecurityActionId,
            scopeId = ScopeIds.Unit,
            version = granted.Version
        });
        Assert.Equal(ScopeIds.Unit, Assert.Single((await Admin.Get<RoleResponse>($"api/roles/{roleId}")).Privileges).ScopeId);
    }
}
