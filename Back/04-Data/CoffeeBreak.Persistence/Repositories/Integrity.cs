using System.Linq.Expressions;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories;

/// <summary>Regras de integridade que o banco não garante sozinho (exclusão lógica).</summary>
internal static class Integrity
{
    /// <summary>A referência precisa existir: existente e não excluída, conforme o predicado.</summary>
    public static async Task Require<T>(this IQueryable<T> set, Expression<Func<T, bool>> predicate, string message, CancellationToken cancellationToken)
    {
        if (!await set.AnyAsync(predicate, cancellationToken))
            throw new BusinessException(message);
    }

    /// <summary>Não pode haver registro nesta condição (duplicado ou dependente).</summary>
    public static async Task Forbid<T>(this IQueryable<T> set, Expression<Func<T, bool>> predicate, string message, CancellationToken cancellationToken)
    {
        if (await set.AnyAsync(predicate, cancellationToken))
            throw new BusinessException(message);
    }
}