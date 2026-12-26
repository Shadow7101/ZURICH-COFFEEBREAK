using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Users.UserTeamsDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Users;

public class UserTeamsServiceAuthorization(
    IGenericService<UserTeamRequest, UserTeamResponse, UserTeamShort, UserTeamKey> inner, Authorizer authorizer)
    : AuthorizationDecorator<UserTeamRequest, UserTeamResponse, UserTeamShort, UserTeamKey>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.UserTeams;

    protected override Task<bool> IsInScope(ScopeFilter filter, UserTeamKey Id, CancellationToken cancellationToken)
        => Authorizer.Repository.UserTeamInScope(filter, Id, cancellationToken);

    protected override int MinimumScope(int securityActionId)
        => securityActionId is SecurityActionIds.Create or SecurityActionIds.Update or SecurityActionIds.Delete
            ? ScopeIds.Team
            : ScopeIds.Own;

    protected override Task CheckCreate(Permission permission, UserTeamRequest request, CancellationToken cancellationToken)
        => EnsureCanLink(permission, request.UserId, request.TeamId, cancellationToken);

    protected override async Task CheckUpdate(Permission permission, UserTeamKey Id, UserTeamRequest request, CancellationToken cancellationToken)
    {
        await EnsureCanLink(permission, Id.UserId, Id.TeamId, cancellationToken);
        await EnsureCanLink(permission, request.UserId, request.TeamId, cancellationToken);
    }

    protected override Task CheckDelete(Permission permission, UserTeamKey Id, CancellationToken cancellationToken)
        => EnsureCanLink(permission, Id.UserId, Id.TeamId, cancellationToken);

    private async Task EnsureCanLink(Permission permission, Guid userId, Guid targetId, CancellationToken cancellationToken)
    {
        if (permission.IsAdministrator)
            return;
        await Authorizer.EnsureCanManageUser(permission, userId, cancellationToken);
        Authorizer.Ensure(await Authorizer.Repository.TeamIsReachable(permission.ToFilter(), targetId, cancellationToken));
    }
}
