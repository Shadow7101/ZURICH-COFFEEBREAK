using System.Text.Json;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.Audit;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Auditing;

internal static class ChangeHistoryQueries
{
    /// <summary>Da alteração mais recente para a mais antiga. A autorização é de quem chama.</summary>
    public static async Task<IReadOnlyList<ChangeHistoryItem>> Of<T>(
        this IQueryable<T> history, Guid recordId, CancellationToken cancellationToken) where T : ChangeHistory
    {
        var rows = await history.AsNoTracking()
            .Where(x => x.RecordId == recordId)
            .OrderByDescending(x => x.Version)
            .Select(x => new
            {
                x.Version, x.ChangedAt, x.ChangedById, x.PreviousData, x.NewData, x.ChangedFields,
                Name = x.ChangedBy!.FirstName + " " + x.ChangedBy!.LastName
            })
            .ToListAsync(cancellationToken);

        return rows.Select(x => new ChangeHistoryItem
        {
            Version = x.Version,
            ChangedAt = DateTime.SpecifyKind(x.ChangedAt, DateTimeKind.Utc),
            ChangedById = x.ChangedById,
            ChangedByName = x.Name.Trim(),
            PreviousData = JsonSerializer.Deserialize<JsonElement>(x.PreviousData),
            NewData = JsonSerializer.Deserialize<JsonElement>(x.NewData),
            ChangedFields = JsonSerializer.Deserialize<string[]>(x.ChangedFields)!
        }).ToList();
    }
}
