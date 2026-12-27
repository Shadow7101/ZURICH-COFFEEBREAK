using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.Entities.Location;
using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

/// <summary>Endereço onde o pedido é entregue.</summary>
public class EventLocation : BaseEntity, IAuditableEntity
{
    public Guid UnitId { get; set; }
    public Unit? Unit { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Logradouro.</summary>
    public string Location { get; set; } = string.Empty;

    public string Number { get; set; } = string.Empty;
    public string? Complement { get; set; }
    public string City { get; set; } = string.Empty;
    public int StateId { get; set; }
    public State? State { get; set; }
    public int CountryId { get; set; }
    public Country? Country { get; set; }
    public int MaxPeople { get; set; }
}
