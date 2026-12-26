using CoffeeBreak.Domain.Model.DTO.Common;
namespace CoffeeBreak.Domain.Interfaces.Repositories.Generic;

public interface IGenericRepository<TRequest, TResponse, TShort, TKey> where TRequest : class
{
    Task<TKey> Create(TRequest request, Guid createdById,CancellationToken cancellationToken);
    Task Update(TKey Id, TRequest request, Guid updatedById, CancellationToken cancellationToken);
    Task Delete(TKey Id, Guid deletedById, CancellationToken cancellationToken);
    Task<PagedResult<TShort>> GetAll(ListQuery query, CancellationToken cancellationToken);
    Task<TResponse?> GetById(TKey Id, CancellationToken cancellationToken);
}

/// <summary>Caso padrão: entidades com chave Guid.</summary>
public interface IGenericRepository<TRequest, TResponse, TShort> : IGenericRepository<TRequest, TResponse, TShort, Guid> where TRequest : class
{
}
