using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Users.UserUnitsDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Users;

public class UserUnitsServiceAuthorization(
    IGenericService<UserUnitRequest, UserUnitResponse, UserUnitShort, UserUnitKey> inner, Authorizer authorizer)
    : AuthorizationDecorator<UserUnitRequest, UserUnitResponse, UserUnitShort, UserUnitKey>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.UserUnits;

    protected override Task<bool> IsInScope(ScopeFilter filter, UserUnitKey Id, CancellationToken cancellationToken)
        => Authorizer.Repository.UserUnitInScope(filter, Id, cancellationToken);

    protected override int MinimumScope(int securityActionId)
        => securityActionId is SecurityActionIds.Create or SecurityActionIds.Update or SecurityActionIds.Delete
            ? ScopeIds.Unit
            : ScopeIds.Own;

    protected override Task CheckCreate(Permission permission, UserUnitRequest request, CancellationToken cancellationToken)
        => EnsureCanLink(permission, request.UserId, request.UnitId, cancellationToken);

    protected override async Task CheckUpdate(Permission permission, UserUnitKey Id, UserUnitRequest request, CancellationToken cancellationToken)
    {
        await EnsureCanLink(permission, Id.UserId, Id.UnitId, cancellationToken);
        await EnsureCanLink(permission, request.UserId, request.UnitId, cancellationToken);
    }

    protected override Task CheckDelete(Permission permission, UserUnitKey Id, CancellationToken cancellationToken)
        => EnsureCanLink(permission, Id.UserId, Id.UnitId, cancellationToken);

    private async Task EnsureCanLink(Permission permission, Guid userId, Guid targetId, CancellationToken cancellationToken)
    {
        if (permission.IsAdministrator)
            return;
        await Authorizer.EnsureCanManageUser(permission, userId, cancellationToken);
        Authorizer.Ensure(await Authorizer.Repository.UnitIsReachable(permission.ToFilter(), targetId, cancellationToken));
    }
}
