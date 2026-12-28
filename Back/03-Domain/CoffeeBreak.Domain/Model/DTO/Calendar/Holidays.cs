using System.ComponentModel.DataAnnotations;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;

namespace CoffeeBreak.Domain.Model.DTO.Calendar;

public class HolidayRequest
{
    [Required]
    public DateOnly? Date { get; set; }
    [Required, StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    /// <summary>Obrigatória na alteração.</summary>
    public byte[]? Version { get; set; }
}

public class HolidayResponse : AuditedResponse
{
    public Guid Id { get; set; }
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class HolidayShort
{
    public Guid Id { get; set; }
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
