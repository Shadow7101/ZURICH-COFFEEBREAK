using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Tests.Support;

namespace CoffeeBreak.Tests.Integration;

public class RolePrivilegeTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task A_busca_de_perfis_considera_o_nome_e_a_descricao()
    {
        var name = Unique("perfil");
        var description = Unique("descricao");
        var id = await Admin.Create("api/roles", new { name, description });

        foreach (var term in new[] { name, description })
        {
            var page = await Admin.Get<PagedResult<RoleShort>>($"api/roles?search={Uri.EscapeDataString(term)}");
            Assert.Equal(id, Assert.Single(page.Items).Id);
        }
    }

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
