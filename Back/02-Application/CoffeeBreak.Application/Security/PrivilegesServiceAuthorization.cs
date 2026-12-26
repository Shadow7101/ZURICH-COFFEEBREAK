using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Security.PrivilegesDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Security;

public class PrivilegesServiceAuthorization(
    IGenericService<PrivilegeRequest, PrivilegeResponse, PrivilegeShort, Guid> inner, Authorizer authorizer)
    : AuthorizationDecorator<PrivilegeRequest, PrivilegeResponse, PrivilegeShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Privileges;

    protected override Task<bool> IsInScope(ScopeFilter filter, Guid Id, CancellationToken cancellationToken)
        => Authorizer.Repository.PrivilegeInScope(filter, Id, cancellationToken);

    protected override Task CheckCreate(Permission permission, PrivilegeRequest request, CancellationToken cancellationToken)
        => EnsureCanGrant(permission, request, cancellationToken);

    protected override Task CheckUpdate(Permission permission, Guid Id, PrivilegeRequest request, CancellationToken cancellationToken)
        => EnsureCanGrant(permission, request, cancellationToken);

    /// <summary>Ninguém concede mais do que tem.</summary>
    private async Task EnsureCanGrant(Permission permission, PrivilegeRequest request, CancellationToken cancellationToken)
    {
        if (permission.IsAdministrator)
            return;
        await Authorizer.EnsureCanManageRole(permission, request.RoleId, cancellationToken);
        var url = await Authorizer.Repository.GetResourceUrl(request.ResourceId, cancellationToken);
        Authorizer.Ensure(url != null
            && request.ScopeId >= ScopeIds.Own
            && request.ScopeId <= permission.Access.ScopeFor(url, request.SecurityActionId));
    }
}
