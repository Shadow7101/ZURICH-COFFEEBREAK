using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Users;

public class RolesServiceAuthorization(
    IGenericService<RoleRequest, RoleResponse, RoleShort, Guid> inner, Authorizer authorizer)
    : AuthorizationDecorator<RoleRequest, RoleResponse, RoleShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Roles;

    protected override Task<bool> IsInScope(ScopeFilter filter, Guid Id, CancellationToken cancellationToken)
        => Authorizer.Repository.RoleInScope(filter, Id, cancellationToken);

    protected override Task CheckCreate(Permission permission, RoleRequest request, CancellationToken cancellationToken)
    {
        Authorizer.Ensure(permission.IsAdministrator || !request.IsSystem);
        return Task.CompletedTask;
    }

    protected override Task CheckUpdate(Permission permission, Guid Id, RoleRequest request, CancellationToken cancellationToken)
    {
        Authorizer.Ensure(permission.IsAdministrator || !request.IsSystem);
        return EnsureCanChange(permission, Id, cancellationToken);
    }

    protected override Task CheckDelete(Permission permission, Guid Id, CancellationToken cancellationToken)
        => EnsureCanChange(permission, Id, cancellationToken);

    private async Task EnsureCanChange(Permission permission, Guid roleId, CancellationToken cancellationToken)
    {
        if (permission.IsAdministrator)
            return;
        Authorizer.Ensure(!await Authorizer.Repository.IsSystemRole(roleId, cancellationToken));
        await Authorizer.EnsureCanManageRole(permission, roleId, cancellationToken);
    }
}
