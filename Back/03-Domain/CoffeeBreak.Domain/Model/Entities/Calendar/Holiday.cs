using CoffeeBreak.Domain.Model.Entities.Generic;

namespace CoffeeBreak.Domain.Model.Entities.Calendar;

/// <summary>Feriado: não conta como dia útil na antecedência dos pedidos.</summary>
public class Holiday : BaseEntity, IAuditableEntity
{
    public DateOnly Date { get; set; }

    public string Name { get; set; } = string.Empty;
}
