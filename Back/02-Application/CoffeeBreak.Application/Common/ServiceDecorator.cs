using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;

namespace CoffeeBreak.Application.Common;

/// <summary>Base dos decorators: repassa tudo ao próximo elo.</summary>
public abstract class ServiceDecorator<TRequest, TResponse, TShort, TKey>(IGenericService<TRequest, TResponse, TShort, TKey> inner)
    : IGenericService<TRequest, TResponse, TShort, TKey> where TRequest : class
{
    public virtual Task<TKey> Create(TRequest request, Guid currentUserId, CancellationToken cancellationToken)
        => inner.Create(request, currentUserId, cancellationToken);

    public virtual Task Update(TKey Id, TRequest request, Guid currentUserId, CancellationToken cancellationToken)
        => inner.Update(Id, request, currentUserId, cancellationToken);

    public virtual Task Delete(TKey Id, Guid currentUserId, CancellationToken cancellationToken)
        => inner.Delete(Id, currentUserId, cancellationToken);

    public virtual Task<PagedResult<TShort>> GetAll(ListQuery query, Guid currentUserId, CancellationToken cancellationToken)
        => inner.GetAll(query, currentUserId, cancellationToken);

    public virtual Task<TResponse?> GetById(TKey Id, Guid currentUserId, CancellationToken cancellationToken)
        => inner.GetById(Id, currentUserId, cancellationToken);
}
