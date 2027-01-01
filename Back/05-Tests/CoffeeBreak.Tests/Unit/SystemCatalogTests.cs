using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Domain.Model.Seed;

namespace CoffeeBreak.Tests.Unit;

/// <summary>Coerência do catálogo gravado pelo seed.</summary>
public class SystemCatalogTests
{
    [Fact]
    public void Ids_urls_e_nomes_nao_se_repetem()
    {
        Assert.Distinct(Menus.Modules.Select(x => x.Id));
        Assert.Distinct(Menus.Modules.Select(x => x.Name));
        Assert.Distinct(Menus.Resources.Select(x => x.Id));
        Assert.Distinct(Menus.Resources.Select(x => x.Url));
        Assert.Distinct(Menus.Privileges.Select(x => x.Id));
    }

    [Fact]
    public void Recursos_apontam_para_modulo_e_pai_validos()
        => Assert.All(Menus.Resources, resource =>
        {
            Assert.True(SystemCatalog.IsSystemModule(resource.ModuleId));
            if (resource.ParentId != null)
                Assert.Equal(resource.ModuleId, Assert.Single(Menus.Resources, x => x.Id == resource.ParentId).ModuleId);
        });

    [Fact]
    public void Times_apontam_para_uma_unidade_do_seed()
        => Assert.All(Security.Teams, team => Assert.Contains(Security.Units, x => x.Id == team.UnitId));

    [Fact]
    public void Nenhuma_conta_do_seed_tem_senha()
        => Assert.All(Security.Users, user => Assert.Empty(user.PasswordHash));

    [Fact]
    public void Perfil_padrao_so_consulta()
        => Assert.All(Menus.Privileges.Where(x => x.RoleId == ProtectedAccounts.UserRoleId), privilege =>
        {
            Assert.Contains(privilege.SecurityActionId, new[] { SecurityActionIds.List, SecurityActionIds.Read });
            Assert.InRange(privilege.ScopeId, ScopeIds.Own, ScopeIds.Unit);
        });
}
