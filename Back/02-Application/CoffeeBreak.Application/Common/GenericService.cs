using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;

namespace CoffeeBreak.Application.Common;

/// <summary>Serviço de todas as entidades: o último elo da cadeia, que vai ao repositório.</summary>
public sealed class GenericService<TRequest, TResponse, TShort, TKey>(IGenericRepository<TRequest, TResponse, TShort, TKey> repository)
    : IGenericService<TRequest, TResponse, TShort, TKey> where TRequest : class
{
    public Task<TKey> Create(TRequest request, Guid currentUserId, CancellationToken cancellationToken)
        => repository.Create(request, currentUserId, cancellationToken);

    public Task Update(TKey Id, TRequest request, Guid currentUserId, CancellationToken cancellationToken)
        => repository.Update(Id, request, currentUserId, cancellationToken);

    public Task Delete(TKey Id, Guid currentUserId, CancellationToken cancellationToken)
        => repository.Delete(Id, currentUserId, cancellationToken);

    public Task<PagedResult<TShort>> GetAll(ListQuery query, Guid currentUserId, CancellationToken cancellationToken)
        => repository.GetAll(query, cancellationToken);

    public Task<TResponse?> GetById(TKey Id, Guid currentUserId, CancellationToken cancellationToken)
        => repository.GetById(Id, cancellationToken);
}
