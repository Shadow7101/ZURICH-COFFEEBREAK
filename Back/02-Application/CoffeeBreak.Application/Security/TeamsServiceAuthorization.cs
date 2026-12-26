using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.TeamsDTO;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Security;

public class TeamsServiceAuthorization(
    IGenericService<TeamRequest, TeamResponse, TeamShort, Guid> inner, Authorizer authorizer)
    : AuthorizationDecorator<TeamRequest, TeamResponse, TeamShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Teams;

    protected override Task<bool> IsInScope(ScopeFilter filter, Guid Id, CancellationToken cancellationToken)
        => Authorizer.Repository.TeamInScope(filter, Id, cancellationToken);

    protected override int MinimumScope(int securityActionId)
        => securityActionId == SecurityActionIds.Create ? ScopeIds.Unit : ScopeIds.Own;

    protected override Task CheckCreate(Permission permission, TeamRequest request, CancellationToken cancellationToken)
        => EnsureUnit(permission, request.UnitId, cancellationToken);

    protected override Task CheckUpdate(Permission permission, Guid Id, TeamRequest request, CancellationToken cancellationToken)
        => EnsureUnit(permission, request.UnitId, cancellationToken);

    /// <summary>Uma equipe só pode ser colocada numa unidade do usuário.</summary>
    private async Task EnsureUnit(Permission permission, Guid unitId, CancellationToken cancellationToken)
    {
        if (permission.IsAdministrator)
            return;
        Authorizer.Ensure(await Authorizer.Repository.UnitIsReachable(permission.ToFilter(), unitId, cancellationToken));
    }
}
