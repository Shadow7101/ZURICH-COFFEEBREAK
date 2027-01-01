using System.Text.Json;

namespace CoffeeBreak.Domain.Model.DTO.Common;

public class ChangeHistoryItem
{
    public int Version { get; set; }
    public DateTime ChangedAt { get; set; }
    public Guid ChangedById { get; set; }
    public string ChangedByName { get; set; } = string.Empty;
    public JsonElement PreviousData { get; set; }
    public JsonElement NewData { get; set; }
    public string[] ChangedFields { get; set; } = [];
}
