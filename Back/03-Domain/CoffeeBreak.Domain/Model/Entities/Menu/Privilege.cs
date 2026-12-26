using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.Entities.Security;


namespace CoffeeBreak.Domain.Model.Entities.Menu;

/// <summary>Ação que uma Role pode executar em um Resource, com a abrangência (Scope). Exclusão física (índice único).</summary>
public class Privilege : BaseEntity, IAuditableEntity
{
    public Guid RoleId { get; set; }
    public Role? Role { get; set; } = null;


    public Guid ResourceId { get; set; }
    public Resource? Resource { get; set; } = null;


    public int SecurityActionId { get; set; }
    public SecurityAction? SecurityAction { get; set; }


    public int ScopeId { get; set; }
    public Scope? Scope { get; set; } = null;
}
