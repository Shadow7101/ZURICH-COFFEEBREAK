using CoffeeBreak.Domain.Model.DTO.Common;
namespace CoffeeBreak.Domain.Interfaces.Services.Generic;

public interface IGenericService<TRequest, TResponse, TShort, TKey> where TRequest : class
{
    Task<TKey> Create(TRequest request, Guid currentUserId, CancellationToken cancellationToken);
    Task Update(TKey Id, TRequest request, Guid currentUserId, CancellationToken cancellationToken);
    Task Delete(TKey Id, Guid currentUserId, CancellationToken cancellationToken);
    Task<PagedResult<TShort>> GetAll(ListQuery query, Guid currentUserId, CancellationToken cancellationToken);
    Task<TResponse?> GetById(TKey Id, Guid currentUserId, CancellationToken cancellationToken);
}

/// <summary>Caso padrão: entidades com chave Guid.</summary>
public interface IGenericService<TRequest, TResponse, TShort> : IGenericService<TRequest, TResponse, TShort, Guid> where TRequest : class
{
}
