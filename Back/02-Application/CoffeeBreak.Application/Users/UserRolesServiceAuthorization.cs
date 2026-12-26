using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Users.UserRolesDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Users;

public class UserRolesServiceAuthorization(
    IGenericService<UserRoleRequest, UserRoleResponse, UserRoleShort, UserRoleKey> inner, Authorizer authorizer)
    : AuthorizationDecorator<UserRoleRequest, UserRoleResponse, UserRoleShort, UserRoleKey>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.UserRoles;

    protected override Task<bool> IsInScope(ScopeFilter filter, UserRoleKey Id, CancellationToken cancellationToken)
        => Authorizer.Repository.UserRoleInScope(filter, Id, cancellationToken);

    protected override Task CheckCreate(Permission permission, UserRoleRequest request, CancellationToken cancellationToken)
        => EnsureCanAssign(permission, request.UserId, request.RoleId, cancellationToken);

    protected override async Task CheckUpdate(Permission permission, UserRoleKey Id, UserRoleRequest request, CancellationToken cancellationToken)
    {
        await EnsureCanAssign(permission, Id.UserId, Id.RoleId, cancellationToken);
        await EnsureCanAssign(permission, request.UserId, request.RoleId, cancellationToken);
    }

    protected override Task CheckDelete(Permission permission, UserRoleKey Id, CancellationToken cancellationToken)
        => EnsureCanAssign(permission, Id.UserId, Id.RoleId, cancellationToken);

    private async Task EnsureCanAssign(Permission permission, Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        await Authorizer.EnsureCanManageUser(permission, userId, cancellationToken);
        await Authorizer.EnsureCanManageRole(permission, roleId, cancellationToken);
    }
}
