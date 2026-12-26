using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Persistence.Repositories;

internal static class Concurrency
{
    /// <summary>
    /// Recusa a alteração feita sobre uma leitura antiga. A coluna rowversion cobre o que for gravado
    /// entre esta conferência e o SaveChanges.
    /// </summary>
    public static void EnsureVersion(this BaseEntity entity, byte[]? version)
    {
        if (version == null)
            throw new BusinessException("Informe a versão do registro. Recarregue a tela.");
        if (!entity.RowVersion.AsSpan().SequenceEqual(version))
            throw new ConcurrencyException();
    }
}
