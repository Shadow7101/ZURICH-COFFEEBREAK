using System.Text.Json;
using CoffeeBreak.Domain.Model.Entities.Audit;
using CoffeeBreak.Domain.Model.Entities.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CoffeeBreak.Persistence.Auditing;

/// <summary>Monta o histórico do que vai ser gravado, para entrar no mesmo SaveChanges (e na mesma transação).</summary>
internal static class ChangeRecorder
{
    public static async Task<IReadOnlyList<ChangeHistory>> Record(DbContext context, CancellationToken cancellationToken)
    {
        var entries = context.ChangeTracker.Entries().ToList();
        if (entries.Any(x => x.Entity is ChangeHistory && x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("O histórico de alterações não pode ser alterado nem excluído.");

        var recorded = new List<ChangeHistory>();
        foreach (var entry in entries.Where(x => x.State == EntityState.Modified))
        {
            var rule = AuditRules.All.FirstOrDefault(x => x.EntityType == entry.Metadata.ClrType);
            if (rule == null || !rule.Properties.Any(x => entry.Property(x).IsModified))
                continue;

            var history = await Compare(context, entry, rule, cancellationToken);
            if (history != null)
            {
                context.Add(history);
                recorded.Add(history);
            }
        }

        return recorded;
    }

    private static async Task<ChangeHistory?> Compare(
        DbContext context, EntityEntry entry, AuditRule rule, CancellationToken cancellationToken)
    {
        // Lido do banco, não do rastreador: uma entidade anexada sem leitura não teria o valor anterior.
        var stored = await entry.GetDatabaseValuesAsync(cancellationToken);
        if (stored == null)
            return null; // excluído por outra gravação: o SaveChanges acusa o conflito

        var previous = rule.Properties.ToDictionary(Name, x => Normalize(stored[x]));
        var current = rule.Properties.ToDictionary(Name, x => Normalize(entry.CurrentValues[x]));
        var changed = previous.Keys.Where(x => !Equals(previous[x], current[x])).ToArray();
        if (changed.Length == 0)
            return null;

        var entity = (BaseEntity)entry.Entity;
        // Quem grava precisa informar o autor nesta gravação, e não herdar o da anterior.
        if (entity.UpdatedById == null || !entry.Property(nameof(BaseEntity.UpdatedAt)).IsModified)
            throw new InvalidOperationException("Alteração de campo monitorado sem UpdatedById e UpdatedAt.");

        var history = rule.NewEntry();
        history.Id = Guid.NewGuid();
        history.RecordId = entity.Id;
        history.Version = (await rule.LastVersion(context, entity.Id, cancellationToken) ?? 1) + 1;
        history.PreviousData = JsonSerializer.Serialize(previous);
        history.NewData = JsonSerializer.Serialize(current);
        history.ChangedFields = JsonSerializer.Serialize(changed);
        history.ChangedById = entity.UpdatedById.Value;
        history.ChangedAt = DateTime.UtcNow;
        return history;
    }

    private static string Name(string property) => JsonNamingPolicy.CamelCase.ConvertName(property);

    // Vazio e nulo são o mesmo "não informado".
    private static object? Normalize(object? value) => value is "" ? null : value;
}
