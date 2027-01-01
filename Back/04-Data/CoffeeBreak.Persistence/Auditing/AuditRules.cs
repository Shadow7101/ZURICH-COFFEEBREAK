using CoffeeBreak.Domain.Model.Entities.Audit;
using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.Entities.Security;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Auditing;

/// <summary>
/// O que é monitorado. Para um campo novo, acrescente o nome na regra. Para uma tabela nova: classe de histórico,
/// configuração, regra aqui e migration (com o trigger de somente leitura).
/// </summary>
public static class AuditRules
{
    public static readonly IReadOnlyList<AuditRule> All =
    [
        new AuditRule<User, UserHistory>(
            nameof(User.FirstName), nameof(User.LastName), nameof(User.Cpf), nameof(User.BirthDate),
            nameof(User.MobilePhone), nameof(User.Position))
    ];
}

public abstract class AuditRule(Type entityType, string[] properties)
{
    public Type EntityType { get; } = entityType;
    public IReadOnlyList<string> Properties { get; } = properties;

    internal abstract ChangeHistory NewEntry();
    internal abstract Task<int?> LastVersion(DbContext context, Guid recordId, CancellationToken cancellationToken);
}

public sealed class AuditRule<TEntity, THistory>(params string[] properties) : AuditRule(typeof(TEntity), properties)
    where TEntity : BaseEntity
    where THistory : ChangeHistory, new()
{
    internal override ChangeHistory NewEntry() => new THistory();

    internal override Task<int?> LastVersion(DbContext context, Guid recordId, CancellationToken cancellationToken)
        => context.Set<THistory>().Where(x => x.RecordId == recordId).MaxAsync(x => (int?)x.Version, cancellationToken);
}
