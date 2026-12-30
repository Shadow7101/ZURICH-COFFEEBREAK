using CoffeeBreak.Domain.Model.Entities.Generic;

namespace CoffeeBreak.Domain.Model.Entities.Security;

/// <summary>
/// Tema livre para classificar perfis, mostrado na tela como chip. Não concede acesso nem tem
/// relação com módulos.
/// </summary>
public class RoleTags : BaseEntity, IAuditableEntity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Nome da cor no frontend (primary, success...).</summary>
    public string Color { get; set; } = "primary";

    public ICollection<RoleRoleTags> Roles { get; set; } = [];
}
