using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Users;

public class UsersServiceAuthorization(
    IGenericService<UserRequest, UserResponse, UserShort, Guid> inner, Authorizer authorizer)
    : AuthorizationDecorator<UserRequest, UserResponse, UserShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Users;

    protected override Task<bool> IsInScope(ScopeFilter filter, Guid Id, CancellationToken cancellationToken)
        => Authorizer.Repository.UserInScope(filter, Id, cancellationToken);

    protected override Task CheckCreate(Permission permission, UserRequest request, CancellationToken cancellationToken)
    {
        Authorizer.Ensure(permission.IsAdministrator || !request.IsAdmin);
        return Task.CompletedTask;
    }

    protected override Task CheckUpdate(Permission permission, Guid Id, UserRequest request, CancellationToken cancellationToken)
    {
        Authorizer.Ensure(permission.IsAdministrator || !request.IsAdmin);
        return Authorizer.EnsureCanManageUser(permission, Id, cancellationToken);
    }

    protected override Task CheckDelete(Permission permission, Guid Id, CancellationToken cancellationToken)
        => Authorizer.EnsureCanManageUser(permission, Id, cancellationToken);
}
