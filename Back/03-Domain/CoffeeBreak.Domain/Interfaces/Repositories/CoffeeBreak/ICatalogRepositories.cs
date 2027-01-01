using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;

namespace CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;

public interface IBrandsRepository : IGenericRepository<BrandRequest, BrandResponse, BrandShort>;
public interface ICategoriesRepository : IGenericRepository<CategoryRequest, CategoryResponse, CategoryShort>;
public interface ISuppliersRepository : IGenericRepository<SupplierRequest, SupplierResponse, SupplierShort>;
public interface IEventLocationsRepository : IGenericRepository<EventLocationRequest, EventLocationResponse, EventLocationShort>;
public interface IProductsRepository : IGenericRepository<ProductRequest, ProductResponse, ProductShort>
{
    Task<IReadOnlyList<OrderOption>> SupplierOptions(ScopeFilter filter, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderOption>> BrandOptions(CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderOption>> CategoryOptions(CancellationToken cancellationToken);
    /// <summary>Nulo quando o produto não tem imagem ou foi excluído.</summary>
    Task<ProductImageContent?> GetImage(Guid id, CancellationToken cancellationToken);
    Task SetImage(Guid id, byte[] content, string contentType, Guid userId, CancellationToken cancellationToken);
    Task RemoveImage(Guid id, CancellationToken cancellationToken);
}
public interface ISupplierUnitsRepository : IGenericRepository<SupplierUnitRequest, SupplierUnitResponse, SupplierUnitShort, SupplierUnitKey>;
public interface ISupplierUsersRepository : IGenericRepository<SupplierUserRequest, SupplierUserResponse, SupplierUserShort, SupplierUserKey>
{
    Task<IReadOnlyList<SupplierUserCandidate>> GetCandidates(string? search, CancellationToken cancellationToken);
}

/// <summary>Consultas de alcance usadas pela autorização do módulo.</summary>
public interface ICoffeeBreakAccess
{
    /// <summary>Usuário vinculado a algum fornecedor (externo).</summary>
    Task<bool> IsSupplierUser(Guid userId, CancellationToken cancellationToken);
    Task<bool> IsFacilities(Guid userId, CancellationToken cancellationToken);
    Task<bool> IsLinkedToSupplier(Guid userId, Guid supplierId, CancellationToken cancellationToken);
    Task<bool> SupplierInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    Task<bool> ProductInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    Task<bool> EventLocationInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    /// <summary>A unidade está no alcance por vínculo (unidade ou equipe do usuário).</summary>
    Task<bool> UnitAllowed(ScopeFilter filter, Guid unitId, CancellationToken cancellationToken);
    Task<(Guid SupplierId, int QuantityPerPerson)?> ProductOwner(Guid productId, CancellationToken cancellationToken);
}
