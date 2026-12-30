using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;

namespace CoffeeBreak.Application.Common;

/// <param name="sessionData">Verdadeiro para dados que a autenticação também altera (usuários e tokens).</param>
public sealed class CacheDecorator<TRequest, TResponse, TShort, TKey>(
    IGenericService<TRequest, TResponse, TShort, TKey> inner, DataCache cache, bool sessionData = false)
    : ServiceDecorator<TRequest, TResponse, TShort, TKey>(inner)
    where TRequest : class where TResponse : class
{
    public override Task<PagedResult<TShort>> GetAll(ListQuery query, Guid currentUserId, CancellationToken cancellationToken)
        => cache.GetPage($"{typeof(TRequest).Name}_{typeof(TShort).Name}_{currentUserId}_{query.LinkedId}_{query.LinkedCode}_{query.Filter}_{string.Join(',', query.RoleTagIds?.Order() ?? Enumerable.Empty<Guid>())}", query,
            () => base.GetAll(query, currentUserId, cancellationToken), sessionData);

    public override Task<TResponse?> GetById(TKey Id, Guid currentUserId, CancellationToken cancellationToken)
        => cache.GetItem($"{typeof(TRequest).Name}_{typeof(TResponse).Name}_{Id}_{currentUserId}",
            () => base.GetById(Id, currentUserId, cancellationToken), sessionData);

    public override Task<TKey> Create(TRequest request, Guid currentUserId, CancellationToken cancellationToken)
        => cache.Write(() => base.Create(request, currentUserId, cancellationToken));

    public override Task Update(TKey Id, TRequest request, Guid currentUserId, CancellationToken cancellationToken)
        => cache.Write(() => base.Update(Id, request, currentUserId, cancellationToken));

    public override Task Delete(TKey Id, Guid currentUserId, CancellationToken cancellationToken)
        => cache.Write(() => base.Delete(Id, currentUserId, cancellationToken));
}
