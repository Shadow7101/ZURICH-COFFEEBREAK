using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Security.ResourcesDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Security;

public class ResourcesServiceAuthorization(
    IGenericService<ResourceRequest, ResourceResponse, ResourceShort, Guid> inner, Authorizer authorizer)
    : AuthorizationDecorator<ResourceRequest, ResourceResponse, ResourceShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Resources;

    protected override Task<bool> IsInScope(ScopeFilter filter, Guid Id, CancellationToken cancellationToken)
        => Authorizer.Repository.ResourceInScope(filter, Id, cancellationToken);

    protected override Task CheckUpdate(Permission permission, Guid Id, ResourceRequest request, CancellationToken cancellationToken)
        => EnsureCanChange(permission, Id);

    protected override Task CheckDelete(Permission permission, Guid Id, CancellationToken cancellationToken)
        => EnsureCanChange(permission, Id);

    /// <summary>O catálogo de sistema sustenta as permissões: só o Administrador o altera.</summary>
    private static Task EnsureCanChange(Permission permission, Guid Id)
    {
        Authorizer.Ensure(permission.IsAdministrator || !SystemCatalog.IsSystemResource(Id));
        return Task.CompletedTask;
    }
}
