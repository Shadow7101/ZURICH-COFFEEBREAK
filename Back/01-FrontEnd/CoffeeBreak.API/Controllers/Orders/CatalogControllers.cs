using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.API.Security;
using CoffeeBreak.Application.Orders;
using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.More;
using CoffeeBreak.Application.Security.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Orders;

[Route("api/brands")]
public class BrandsController(IGenericService<BrandRequest, BrandResponse, BrandShort, Guid> service)
    : KeyedController<BrandRequest, BrandResponse, BrandShort, Guid>(service);

[Route("api/categories")]
public class CategoriesController(IGenericService<CategoryRequest, CategoryResponse, CategoryShort, Guid> service)
    : KeyedController<CategoryRequest, CategoryResponse, CategoryShort, Guid>(service);

/// <summary>Listagem com os filtros do módulo.</summary>
public abstract class FilteredController<TRequest, TResponse, TShort, TKey>(IGenericService<TRequest, TResponse, TShort, TKey> service)
    : CrudController<TRequest, TResponse, TShort, TKey>(service) where TRequest : class
{
    [NonAction]
    public override Task<PagedResult<TShort>> GetAll(PageRequest paging, CancellationToken cancellationToken)
        => Filtered(paging, new CatalogFilter(), cancellationToken);

    protected Task<PagedResult<TShort>> Filtered(PageRequest paging, CatalogFilter filter, CancellationToken cancellationToken)
        => Service.GetAll(new ListQuery(paging.Page, paging.PageSize, paging.Search)
            { Filter = filter, Sort = paging.Sort, Descending = paging.Descending },
            CurrentUserId, cancellationToken);
}

[Route("api/suppliers")]
public class SuppliersController(IGenericService<SupplierRequest, SupplierResponse, SupplierShort, Guid> service)
    : FilteredController<SupplierRequest, SupplierResponse, SupplierShort, Guid>(service)
{
    [HttpGet]
    public Task<PagedResult<SupplierShort>> List([FromQuery] PageRequest paging, [FromQuery] Guid? unitId, CancellationToken cancellationToken)
        => Filtered(paging, new CatalogFilter(UnitId: unitId), cancellationToken);

    [HttpGet("{id}")]
    public Task<ActionResult<SupplierResponse>> GetById(Guid id, CancellationToken cancellationToken) => Read(id, cancellationToken);
    [HttpPut("{id}")]
    public Task<IActionResult> Update(Guid id, SupplierRequest request, CancellationToken cancellationToken) => Change(id, request, cancellationToken);
    [HttpDelete("{id}")]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) => Remove(id, cancellationToken);
}

[Route("api/event-locations")]
public class EventLocationsController(IGenericService<EventLocationRequest, EventLocationResponse, EventLocationShort, Guid> service)
    : FilteredController<EventLocationRequest, EventLocationResponse, EventLocationShort, Guid>(service)
{
    [HttpGet]
    public Task<PagedResult<EventLocationShort>> List([FromQuery] PageRequest paging, [FromQuery] Guid? unitId, CancellationToken cancellationToken)
        => Filtered(paging, new CatalogFilter(UnitId: unitId), cancellationToken);

    [HttpGet("{id}")]
    public Task<ActionResult<EventLocationResponse>> GetById(Guid id, CancellationToken cancellationToken) => Read(id, cancellationToken);
    [HttpPut("{id}")]
    public Task<IActionResult> Update(Guid id, EventLocationRequest request, CancellationToken cancellationToken) => Change(id, request, cancellationToken);
    [HttpDelete("{id}")]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) => Remove(id, cancellationToken);
}

[Route("api/products")]
public class ProductsController(IGenericService<ProductRequest, ProductResponse, ProductShort, Guid> service,
    ProductOptionsService options, ProductImageService images)
    : FilteredController<ProductRequest, ProductResponse, ProductShort, Guid>(service)
{
    [HttpGet("{id:guid}/image")]
    public async Task<FileContentResult> GetImage(Guid id, CancellationToken cancellationToken)
        => this.Image(await images.Get(id, CurrentUserId, cancellationToken));

    /// <summary>Formulário multipart com o campo <c>file</c>.</summary>
    [HttpPut("{id:guid}/image")]
    [RequestSizeLimit(ImageRules.MaxBytes + 64 * 1024)]
    public async Task<IActionResult> SetImage(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        await file.CopyToAsync(content, cancellationToken);
        await images.Set(id, content.ToArray(), CurrentUserId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/image")]
    public async Task<IActionResult> RemoveImage(Guid id, CancellationToken cancellationToken)
    {
        await images.Remove(id, CurrentUserId, cancellationToken);
        return NoContent();
    }

    [HttpGet("options/suppliers")]
    public Task<IReadOnlyList<OrderOption>> Suppliers(CancellationToken cancellationToken)
        => options.Suppliers(CurrentUserId, cancellationToken);

    [HttpGet("options/brands")]
    public Task<IReadOnlyList<OrderOption>> Brands(CancellationToken cancellationToken)
        => options.Brands(CurrentUserId, cancellationToken);

    [HttpGet("options/categories")]
    public Task<IReadOnlyList<OrderOption>> Categories(CancellationToken cancellationToken)
        => options.Categories(CurrentUserId, cancellationToken);

    [HttpGet]
    public Task<PagedResult<ProductShort>> List([FromQuery] PageRequest paging, [FromQuery] Guid? supplierId,
        [FromQuery] Guid? categoryId, [FromQuery] Guid? brandId, CancellationToken cancellationToken)
        => Filtered(paging, new CatalogFilter(supplierId, categoryId, brandId), cancellationToken);

    [HttpGet("{id}")]
    public Task<ActionResult<ProductResponse>> GetById(Guid id, CancellationToken cancellationToken) => Read(id, cancellationToken);
    [HttpPut("{id}")]
    public Task<IActionResult> Update(Guid id, ProductRequest request, CancellationToken cancellationToken) => Change(id, request, cancellationToken);
    [HttpDelete("{id}")]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) => Remove(id, cancellationToken);
}

[Route("api/supplier-units")]
public class SupplierUnitsController(IGenericService<SupplierUnitRequest, SupplierUnitResponse, SupplierUnitShort, SupplierUnitKey> service)
    : FilteredController<SupplierUnitRequest, SupplierUnitResponse, SupplierUnitShort, SupplierUnitKey>(service)
{
    [HttpGet]
    public Task<PagedResult<SupplierUnitShort>> List([FromQuery] PageRequest paging, [FromQuery] Guid? supplierId, CancellationToken cancellationToken)
        => Filtered(paging, new CatalogFilter(supplierId), cancellationToken);

    [HttpGet("{supplierId:guid}/{id:guid}")]
    public Task<ActionResult<SupplierUnitResponse>> GetById(Guid supplierId, Guid id, CancellationToken cancellationToken)
        => Read(new SupplierUnitKey(supplierId, id), cancellationToken);
    [HttpDelete("{supplierId:guid}/{id:guid}")]
    public Task<IActionResult> Delete(Guid supplierId, Guid id, CancellationToken cancellationToken)
        => Remove(new SupplierUnitKey(supplierId, id), cancellationToken);
}

[Route("api/supplier-users")]
public class SupplierUsersController(
    IGenericService<SupplierUserRequest, SupplierUserResponse, SupplierUserShort, SupplierUserKey> service,
    ISupplierUsersRepository users, ICoffeeBreakAccess access, Authorizer authorizer)
    : FilteredController<SupplierUserRequest, SupplierUserResponse, SupplierUserShort, SupplierUserKey>(service)
{
    [HttpGet]
    public Task<PagedResult<SupplierUserShort>> List([FromQuery] PageRequest paging, [FromQuery] Guid? supplierId, CancellationToken cancellationToken)
        => Filtered(paging, new CatalogFilter(supplierId), cancellationToken);

    /// <summary>Usuários que podem ser vinculados a um fornecedor.</summary>
    [HttpGet("candidates")]
    public async Task<IReadOnlyList<SupplierUserCandidate>> Candidates([FromQuery] string? search, CancellationToken cancellationToken)
    {
        await authorizer.Require(CurrentUserId, ResourceKeys.SupplierUsers, SecurityActionIds.Create, cancellationToken);
        Authorizer.Ensure(!await access.IsSupplierUser(CurrentUserId, cancellationToken));
        return await users.GetCandidates(search, cancellationToken);
    }

    [HttpGet("{supplierId:guid}/{id:guid}")]
    public Task<ActionResult<SupplierUserResponse>> GetById(Guid supplierId, Guid id, CancellationToken cancellationToken)
        => Read(new SupplierUserKey(supplierId, id), cancellationToken);
    [HttpDelete("{supplierId:guid}/{id:guid}")]
    public Task<IActionResult> Delete(Guid supplierId, Guid id, CancellationToken cancellationToken)
        => Remove(new SupplierUserKey(supplierId, id), cancellationToken);
}
