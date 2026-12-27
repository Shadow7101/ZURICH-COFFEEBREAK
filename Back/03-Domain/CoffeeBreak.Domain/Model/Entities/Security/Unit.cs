using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.Entities.Location;

namespace CoffeeBreak.Domain.Model.Entities.Security;

public class Unit : BaseEntity, IAuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Código da unidade (centro de custo ou filial). Único quando informado.</summary>
    public string? Code { get; set; }

    public string? City { get; set; }

    public int? CountryId { get; set; }

    public Country? Country { get; set; }

    public int? StateId { get; set; }

    public State? State { get; set; }

    /// <summary>Responsável pela unidade. Apenas informativo: não concede permissão.</summary>
    public Guid? ManagerId { get; set; }

    public User? Manager { get; set; }

    public IEnumerable<UserUnit> Users { get; set; } = new List<UserUnit>();
}
