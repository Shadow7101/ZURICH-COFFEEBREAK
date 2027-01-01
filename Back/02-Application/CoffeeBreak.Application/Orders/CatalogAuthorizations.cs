using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Orders;

/// <summary>Recusa o usuário de fornecedor, qualquer que seja o privilégio do perfil.</summary>
internal static class InternalOnly
{
    public static async Task EnsureInternal(this ICoffeeBreakAccess access, Permission permission, CancellationToken cancellationToken)
        => Authorizer.Ensure(!await access.IsSupplierUser(permission.Access.UserId, cancellationToken));
}

public class BrandsServiceAuthorization(
    IGenericService<BrandRequest, BrandResponse, BrandShort, Guid> inner, Authorizer authorizer, ICoffeeBreakAccess access)
    : AuthorizationDecorator<BrandRequest, BrandResponse, BrandShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Brands;

    // Cadastro compartilhado entre os fornecedores: só usuário interno grava.
    protected override Task CheckCreate(Permission permission, BrandRequest request, CancellationToken cancellationToken)
        => access.EnsureInternal(permission, cancellationToken);

    protected override Task CheckUpdate(Permission permission, Guid Id, BrandRequest request, CancellationToken cancellationToken)
        => access.EnsureInternal(permission, cancellationToken);

    protected override Task CheckDelete(Permission permission, Guid Id, CancellationToken cancellationToken)
        => access.EnsureInternal(permission, cancellationToken);
}

public class CategoriesServiceAuthorization(
    IGenericService<CategoryRequest, CategoryResponse, CategoryShort, Guid> inner, Authorizer authorizer, ICoffeeBreakAccess access)
    : AuthorizationDecorator<CategoryRequest, CategoryResponse, CategoryShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Categories;

    // Cadastro compartilhado entre os fornecedores: só usuário interno grava.
    protected override Task CheckCreate(Permission permission, CategoryRequest request, CancellationToken cancellationToken)
        => access.EnsureInternal(permission, cancellationToken);

    protected override Task CheckUpdate(Permission permission, Guid Id, CategoryRequest request, CancellationToken cancellationToken)
        => access.EnsureInternal(permission, cancellationToken);

    protected override Task CheckDelete(Permission permission, Guid Id, CancellationToken cancellationToken)
        => access.EnsureInternal(permission, cancellationToken);
}

public class SuppliersServiceAuthorization(
    IGenericService<SupplierRequest, SupplierResponse, SupplierShort, Guid> inner, Authorizer authorizer, ICoffeeBreakAccess access)
    : AuthorizationDecorator<SupplierRequest, SupplierResponse, SupplierShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Suppliers;

    protected override Task<bool> IsInScope(ScopeFilter filter, Guid Id, CancellationToken cancellationToken)
        => access.SupplierInScope(filter, Id, cancellationToken);

    // O cadastro do fornecedor é mantido por usuário interno, inclusive o do próprio.
    protected override Task CheckCreate(Permission permission, SupplierRequest request, CancellationToken cancellationToken)
        => access.EnsureInternal(permission, cancellationToken);

    protected override Task CheckUpdate(Permission permission, Guid Id, SupplierRequest request, CancellationToken cancellationToken)
        => access.EnsureInternal(permission, cancellationToken);

    protected override Task CheckDelete(Permission permission, Guid Id, CancellationToken cancellationToken)
        => access.EnsureInternal(permission, cancellationToken);
}

public class ProductsServiceAuthorization(
    IGenericService<ProductRequest, ProductResponse, ProductShort, Guid> inner, Authorizer authorizer, ICoffeeBreakAccess access)
    : AuthorizationDecorator<ProductRequest, ProductResponse, ProductShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Products;

    protected override Task<bool> IsInScope(ScopeFilter filter, Guid Id, CancellationToken cancellationToken)
        => access.ProductInScope(filter, Id, cancellationToken);

    /// <summary>O fornecedor só cadastra os próprios produtos, e o limite começa em 1.</summary>
    protected override async Task CheckCreate(Permission permission, ProductRequest request, CancellationToken cancellationToken)
    {
        var userId = permission.Access.UserId;
        if (!await access.IsSupplierUser(userId, cancellationToken))
            return;
        Authorizer.Ensure(await access.IsLinkedToSupplier(userId, request.SupplierId!.Value, cancellationToken));
        request.QuantityPerPerson = 1;
    }

    /// <summary>O fornecedor não altera o limite por participante.</summary>
    protected override async Task CheckUpdate(Permission permission, Guid Id, ProductRequest request, CancellationToken cancellationToken)
    {
        if (await access.IsSupplierUser(permission.Access.UserId, cancellationToken)
            && await access.ProductOwner(Id, cancellationToken) is { } current)
            request.QuantityPerPerson = current.QuantityPerPerson;
    }
}

public class EventLocationsServiceAuthorization(
    IGenericService<EventLocationRequest, EventLocationResponse, EventLocationShort, Guid> inner, Authorizer authorizer,
    ICoffeeBreakAccess access)
    : AuthorizationDecorator<EventLocationRequest, EventLocationResponse, EventLocationShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.EventLocations;

    protected override Task<bool> IsInScope(ScopeFilter filter, Guid Id, CancellationToken cancellationToken)
        => access.EventLocationInScope(filter, Id, cancellationToken);

    protected override int MinimumScope(int securityActionId)
        => securityActionId >= SecurityActionIds.Create ? ScopeIds.Team : ScopeIds.Own;

    protected override Task CheckCreate(Permission permission, EventLocationRequest request, CancellationToken cancellationToken)
        => EnsureUnit(permission, request.UnitId!.Value, cancellationToken);

    protected override Task CheckUpdate(Permission permission, Guid Id, EventLocationRequest request, CancellationToken cancellationToken)
        => EnsureUnit(permission, request.UnitId!.Value, cancellationToken);

    private async Task EnsureUnit(Permission permission, Guid unitId, CancellationToken cancellationToken)
    {
        if (!permission.IsAdministrator)
            Authorizer.Ensure(await access.UnitAllowed(permission.ToFilter(), unitId, cancellationToken));
    }
}

public class SupplierUnitsServiceAuthorization(
    IGenericService<SupplierUnitRequest, SupplierUnitResponse, SupplierUnitShort, SupplierUnitKey> inner, Authorizer authorizer,
    ICoffeeBreakAccess access)
    : AuthorizationDecorator<SupplierUnitRequest, SupplierUnitResponse, SupplierUnitShort, SupplierUnitKey>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.SupplierUnits;

    protected override Task<bool> IsInScope(ScopeFilter filter, SupplierUnitKey Id, CancellationToken cancellationToken)
        => access.UnitAllowed(filter, Id.UnitId, cancellationToken);

    protected override int MinimumScope(int securityActionId)
        => securityActionId >= SecurityActionIds.Create ? ScopeIds.Team : ScopeIds.Own;

    protected override async Task CheckCreate(Permission permission, SupplierUnitRequest request, CancellationToken cancellationToken)
    {
        if (!permission.IsAdministrator)
            Authorizer.Ensure(await access.UnitAllowed(permission.ToFilter(), request.UnitId, cancellationToken));
    }
}

public class SupplierUsersServiceAuthorization(
    IGenericService<SupplierUserRequest, SupplierUserResponse, SupplierUserShort, SupplierUserKey> inner, Authorizer authorizer,
    ICoffeeBreakAccess access)
    : AuthorizationDecorator<SupplierUserRequest, SupplierUserResponse, SupplierUserShort, SupplierUserKey>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.SupplierUsers;

    protected override async Task<bool> IsInScope(ScopeFilter filter, SupplierUserKey Id, CancellationToken cancellationToken)
        => !await access.IsSupplierUser(filter.UserId, cancellationToken);

    protected override async Task CheckCreate(Permission permission, SupplierUserRequest request, CancellationToken cancellationToken)
        => Authorizer.Ensure(!await access.IsSupplierUser(permission.Access.UserId, cancellationToken));
}
