using CoffeeBreak.Domain.Model.Entities.Generic;

namespace CoffeeBreak.Domain.Model.Entities.Security;

public class Unit : BaseEntity, IAuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Código da unidade (centro de custo ou filial). Único quando informado.</summary>
    public string? Code { get; set; }

    public string? City { get; set; }

    /// <summary>Sigla do estado (UF).</summary>
    public string? State { get; set; }

    /// <summary>Responsável pela unidade. Apenas informativo: não concede permissão.</summary>
    public Guid? ManagerId { get; set; }

    public User? Manager { get; set; }

    public IEnumerable<UserUnit> Users { get; set; } = new List<UserUnit>();
}
