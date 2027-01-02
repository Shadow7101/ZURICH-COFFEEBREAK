using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Orders;

internal static class Text
{
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>Marcas e categorias: nome e descrição, visíveis a todos que têm o privilégio.</summary>
public abstract class NamedCatalogRepository<TEntity, TRequest, TResponse, TShort>(AppDbContext context)
    : IGenericRepository<TRequest, TResponse, TShort, Guid>
    where TEntity : NamedCatalog, new()
    where TRequest : CatalogRequest
    where TResponse : CatalogResponse, new()
    where TShort : CatalogShort, new()
{
    protected AppDbContext Context { get; } = context;

    protected abstract string Duplicated { get; }

    protected abstract Task<bool> HasProducts(Guid id, CancellationToken cancellationToken);

    public async Task<Guid> Create(TRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await EnsureName(null, request, cancellationToken);
        var entity = new TEntity { Id = Guid.NewGuid(), CreatedAt = DateTime.UtcNow, CreatedById = createdById };
        Apply(entity, request);
        Context.Set<TEntity>().Add(entity);
        await Context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, TRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.EnsureVersion(request.Version);
        await EnsureName(Id, request, cancellationToken);
        Apply(entity, request);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;
        await Context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        if (await HasProducts(Id, cancellationToken))
            throw new BusinessException("Há produtos usando este registro. Inative-o em vez de excluir.");
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;
        await Context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<TShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        query.RequireScope();
        var items = Context.Set<TEntity>().AsNoTracking().Where(x => !x.IsDeleted);
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term));

        return await items
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new TShort { Id = x.Id, Name = x.Name, Description = x.Description, IsActive = x.IsActive })
            .ToPage(query, cancellationToken);
    }

    public async Task<TResponse?> GetById(Guid Id, CancellationToken cancellationToken)
        => await Context.Set<TEntity>().AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new TResponse
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                IsActive = x.IsActive,
                Version = x.RowVersion,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<TEntity> Find(Guid id, CancellationToken cancellationToken)
        => await Context.Set<TEntity>().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Registro não encontrado.");

    private Task EnsureName(Guid? id, TRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        return Context.Set<TEntity>().Forbid(x => x.Id != id && x.Name == name && !x.IsDeleted, Duplicated, cancellationToken);
    }

    private static void Apply(TEntity entity, TRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Description = Text.Clean(request.Description);
        entity.IsActive = request.IsActive;
    }
}

public class BrandRepository(AppDbContext context)
    : NamedCatalogRepository<Brand, BrandRequest, BrandResponse, BrandShort>(context), IBrandsRepository
{
    protected override string Duplicated => "Já existe uma marca com este nome.";

    protected override Task<bool> HasProducts(Guid id, CancellationToken cancellationToken)
        => Context.Products.AnyAsync(x => x.BrandId == id && !x.IsDeleted, cancellationToken);
}

public class CategoryRepository(AppDbContext context)
    : NamedCatalogRepository<Category, CategoryRequest, CategoryResponse, CategoryShort>(context), ICategoriesRepository
{
    protected override string Duplicated => "Já existe uma categoria com este nome.";

    protected override Task<bool> HasProducts(Guid id, CancellationToken cancellationToken)
        => Context.Products.AnyAsync(x => x.CategoryId == id && !x.IsDeleted, cancellationToken);
}

public class SupplierRepository(AppDbContext context) : ISuppliersRepository
{
    public async Task<Guid> Create(SupplierRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        var cnpj = await Validate(null, request, cancellationToken);
        var entity = new Supplier { Id = Guid.NewGuid(), CreatedAt = DateTime.UtcNow, CreatedById = createdById };
        Apply(entity, request, cnpj);
        context.Suppliers.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, SupplierRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.EnsureVersion(request.Version);
        var cnpj = await Validate(Id, request, cancellationToken);
        Apply(entity, request, cnpj);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        await context.Products.Forbid(x => x.SupplierId == Id && !x.IsDeleted,
            "O fornecedor possui produtos. Inative-o em vez de excluir.", cancellationToken);
        await context.Orders.Forbid(x => x.SupplierId == Id,
            "O fornecedor possui pedidos. Inative-o em vez de excluir.", cancellationToken);
        await context.Approvers.Forbid(x => x.SupplierId == Id && !x.User!.IsDeleted,
            "O fornecedor possui usuários vinculados.", cancellationToken);

        context.SupplierUnits.RemoveRange(await context.SupplierUnits.Where(x => x.SupplierId == Id).ToListAsync(cancellationToken));
        context.Approvers.RemoveRange(await context.Approvers.Where(x => x.SupplierId == Id).ToListAsync(cancellationToken));
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<SupplierShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = context.VisibleSuppliers(query.RequireScope()).AsNoTracking();
        if (query.Filter?.UnitId is { } unitId)
            items = items.Where(x => context.SupplierUnits.Any(u => u.SupplierId == x.Id && u.UnitId == unitId));
        if (query.Term is { } term)
        {
            var document = OrderRules.NormalizeCnpj(term);
            items = items.Where(x => x.Name.Contains(term) || x.LegalName.Contains(term)
                || (document != "" && x.Cnpj.Contains(document)));
        }

        return await items
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new SupplierShort { Id = x.Id, Name = x.Name, Cnpj = x.Cnpj, Email = x.Email, IsActive = x.IsActive })
            .ToPage(query, cancellationToken);
    }

    public async Task<SupplierResponse?> GetById(Guid Id, CancellationToken cancellationToken)
        => await context.Suppliers.AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new SupplierResponse
            {
                Id = x.Id,
                Name = x.Name,
                LegalName = x.LegalName,
                Cnpj = x.Cnpj,
                Phone = x.Phone,
                Email = x.Email,
                Description = x.Description,
                IsActive = x.IsActive,
                Version = x.RowVersion,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<Supplier> Find(Guid id, CancellationToken cancellationToken)
        => await context.Suppliers.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Fornecedor não encontrado.");

    private async Task<string> Validate(Guid? id, SupplierRequest request, CancellationToken cancellationToken)
    {
        if (!OrderRules.IsValidCnpj(request.Cnpj))
            throw new BusinessException("CNPJ inválido.");

        var cnpj = OrderRules.NormalizeCnpj(request.Cnpj);
        await context.Suppliers.Forbid(x => x.Id != id && x.Cnpj == cnpj && !x.IsDeleted,
            "Já existe um fornecedor com este CNPJ.", cancellationToken);
        return cnpj;
    }

    private static void Apply(Supplier entity, SupplierRequest request, string cnpj)
    {
        entity.Name = request.Name.Trim();
        entity.LegalName = request.LegalName.Trim();
        entity.Cnpj = cnpj;
        entity.Phone = Text.Clean(request.Phone);
        entity.Email = request.Email.Trim();
        entity.Description = Text.Clean(request.Description);
        entity.IsActive = request.IsActive;
    }
}

public class EventLocationRepository(AppDbContext context) : IEventLocationsRepository
{
    public async Task<Guid> Create(EventLocationRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        var countryId = await Validate(null, request, cancellationToken);
        var entity = new EventLocation { Id = Guid.NewGuid(), CreatedAt = DateTime.UtcNow, CreatedById = createdById };
        Apply(entity, request, countryId);
        context.EventLocations.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, EventLocationRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.EnsureVersion(request.Version);
        var countryId = await Validate(Id, request, cancellationToken);
        if (entity.UnitId != request.UnitId)
            await context.Orders.Forbid(x => x.EventLocationId == Id,
                "O local já foi usado em pedidos e não pode mudar de unidade.", cancellationToken);
        Apply(entity, request, countryId);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        await context.Orders.Forbid(x => x.EventLocationId == Id,
            "O local possui pedidos. Inative-o em vez de excluir.", cancellationToken);
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<EventLocationShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = context.VisibleEventLocations(query.RequireScope()).AsNoTracking();
        if (query.Filter?.UnitId is { } unitId)
            items = items.Where(x => x.UnitId == unitId);
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term) || x.Location.Contains(term) || x.City.Contains(term));

        return await items
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new EventLocationShort
            {
                Id = x.Id,
                Name = x.Name,
                UnitName = x.Unit!.Name,
                City = x.City,
                StateCode = x.State!.Code,
                MaxPeople = x.MaxPeople,
                IsActive = x.IsActive
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<EventLocationResponse?> GetById(Guid Id, CancellationToken cancellationToken)
        => await context.EventLocations.AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new EventLocationResponse
            {
                Id = x.Id,
                UnitId = x.UnitId,
                UnitName = x.Unit!.Name,
                Name = x.Name,
                Location = x.Location,
                Number = x.Number,
                Complement = x.Complement,
                City = x.City,
                StateId = x.StateId,
                StateCode = x.State!.Code,
                CountryId = x.CountryId,
                MaxPeople = x.MaxPeople,
                IsActive = x.IsActive,
                Version = x.RowVersion,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<EventLocation> Find(Guid id, CancellationToken cancellationToken)
        => await context.EventLocations.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Local não encontrado.");

    /// <summary>Valida os dados e devolve o país do estado.</summary>
    private async Task<int> Validate(Guid? id, EventLocationRequest request, CancellationToken cancellationToken)
    {
        await context.Units.Require(x => x.Id == request.UnitId && !x.IsDeleted, "Unidade inexistente.", cancellationToken);
        var name = request.Name.Trim();
        await context.EventLocations.Forbid(x => x.Id != id && x.UnitId == request.UnitId && x.Name == name && !x.IsDeleted,
            "Já existe um local com este nome na unidade.", cancellationToken);
        var state = await context.States.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.StateId, cancellationToken)
            ?? throw new BusinessException("Estado não encontrado.");
        return state.CountryId;
    }

    private static void Apply(EventLocation entity, EventLocationRequest request, int countryId)
    {
        entity.UnitId = request.UnitId!.Value;
        entity.Name = request.Name.Trim();
        entity.Location = request.Location.Trim();
        entity.Number = request.Number.Trim();
        entity.Complement = Text.Clean(request.Complement);
        entity.City = request.City.Trim();
        entity.StateId = request.StateId!.Value;
        entity.CountryId = countryId;
        entity.MaxPeople = request.MaxPeople;
        entity.IsActive = request.IsActive;
    }
}

public class ProductRepository(AppDbContext context) : IProductsRepository
{
    public async Task<IReadOnlyList<OrderOption>> SupplierOptions(ScopeFilter filter, CancellationToken cancellationToken)
        => await context.VisibleSuppliers(filter).AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new OrderOption { Id = x.Id, Name = x.Name })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OrderOption>> BrandOptions(CancellationToken cancellationToken)
        => await context.Brands.AsNoTracking().Where(x => !x.IsDeleted).OrderBy(x => x.Name)
            .Select(x => new OrderOption { Id = x.Id, Name = x.Name, IsActive = x.IsActive })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OrderOption>> CategoryOptions(CancellationToken cancellationToken)
        => await context.Categories.AsNoTracking().Where(x => !x.IsDeleted).OrderBy(x => x.Name)
            .Select(x => new OrderOption { Id = x.Id, Name = x.Name, IsActive = x.IsActive })
            .ToListAsync(cancellationToken);

    public async Task<Guid> Create(ProductRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await Validate(null, null, request, cancellationToken);
        var entity = new Product
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            CreatedById = createdById,
            SupplierId = request.SupplierId!.Value
        };
        Apply(entity, request);
        context.Products.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, ProductRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.EnsureVersion(request.Version);
        if (request.SupplierId != entity.SupplierId)
            throw new BusinessException("O fornecedor do produto não pode ser alterado.");
        await Validate(Id, entity, request, cancellationToken);
        Apply(entity, request);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        await context.OrderItems.Forbid(x => x.ProductId == Id,
            "O produto está em pedidos. Inative-o em vez de excluir.", cancellationToken);
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<ProductShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = context.VisibleProducts(query.RequireScope()).AsNoTracking();
        if (query.Filter?.SupplierId is { } supplierId)
            items = items.Where(x => x.SupplierId == supplierId);
        if (query.Filter?.CategoryId is { } categoryId)
            items = items.Where(x => x.CategoryId == categoryId);
        if (query.Filter?.BrandId is { } brandId)
            items = items.Where(x => x.BrandId == brandId);
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term) || x.Brand!.Name.Contains(term) || x.Category!.Name.Contains(term));

        return await items
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new ProductShort
            {
                Id = x.Id,
                Name = x.Name,
                SupplierName = x.Supplier!.Name,
                CategoryName = x.Category!.Name,
                BrandName = x.Brand!.Name,
                UnitPrice = x.UnitPrice,
                QuantityPerPerson = x.QuantityPerPerson,
                HasImage = x.Image != null,
                IsActive = x.IsActive
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<ProductResponse?> GetById(Guid Id, CancellationToken cancellationToken)
        => await context.Products.AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new ProductResponse
            {
                Id = x.Id,
                SupplierId = x.SupplierId,
                SupplierName = x.Supplier!.Name,
                BrandId = x.BrandId,
                BrandName = x.Brand!.Name,
                CategoryId = x.CategoryId,
                CategoryName = x.Category!.Name,
                Name = x.Name,
                Description = x.Description,
                UnitPrice = x.UnitPrice,
                QuantityPerPerson = x.QuantityPerPerson,
                UnitOfMeasure = x.UnitOfMeasure,
                IsActive = x.IsActive,
                ImageVersion = x.Image == null ? null : x.Image.UpdatedAt,
                Version = x.RowVersion,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);

    public Task<ProductImageContent?> GetImage(Guid id, CancellationToken cancellationToken)
        => context.ProductImages.AsNoTracking()
            .Where(x => x.ProductId == id && !x.Product!.IsDeleted)
            .Select(x => new ProductImageContent { Content = x.Content, ContentType = x.ContentType, UpdatedAt = x.UpdatedAt })
            .FirstOrDefaultAsync(cancellationToken);

    public async Task SetImage(Guid id, byte[] content, string contentType, Guid userId, CancellationToken cancellationToken)
    {
        await Find(id, cancellationToken);
        var image = await context.ProductImages.FirstOrDefaultAsync(x => x.ProductId == id, cancellationToken);
        if (image == null)
            context.ProductImages.Add(image = new ProductImage { ProductId = id });
        image.Content = content;
        image.ContentType = contentType;
        image.UpdatedAt = DateTime.UtcNow;
        image.UpdatedById = userId;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveImage(Guid id, CancellationToken cancellationToken)
        => await context.ProductImages.Where(x => x.ProductId == id).ExecuteDeleteAsync(cancellationToken);

    private async Task<Product> Find(Guid id, CancellationToken cancellationToken)
        => await context.Products.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Produto não encontrado.");

    private async Task Validate(Guid? id, Product? current, ProductRequest request, CancellationToken cancellationToken)
    {
        await context.Suppliers.Require(x => x.Id == request.SupplierId && !x.IsDeleted, "Fornecedor inexistente.", cancellationToken);
        // Marca ou categoria inativada depois continua válida no produto que já a usa.
        if (current?.BrandId != request.BrandId)
            await context.Brands.Require(x => x.Id == request.BrandId && !x.IsDeleted && x.IsActive, "Marca inexistente ou inativa.", cancellationToken);
        if (current?.CategoryId != request.CategoryId)
            await context.Categories.Require(x => x.Id == request.CategoryId && !x.IsDeleted && x.IsActive, "Categoria inexistente ou inativa.", cancellationToken);
        var name = request.Name.Trim();
        await context.Products.Forbid(x => x.Id != id && x.SupplierId == request.SupplierId && x.Name == name && !x.IsDeleted,
            "O fornecedor já possui um produto com este nome.", cancellationToken);
    }

    private static void Apply(Product entity, ProductRequest request)
    {
        entity.BrandId = request.BrandId!.Value;
        entity.CategoryId = request.CategoryId!.Value;
        entity.Name = request.Name.Trim();
        entity.Description = Text.Clean(request.Description);
        entity.UnitPrice = decimal.Round(request.UnitPrice, 2);
        entity.QuantityPerPerson = request.QuantityPerPerson;
        entity.UnitOfMeasure = request.UnitOfMeasure;
        entity.IsActive = request.IsActive;
    }
}
