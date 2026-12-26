using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Security;

public class UnitsServiceAuthorization(
    IGenericService<UnitRequest, UnitResponse, UnitShort, Guid> inner, Authorizer authorizer)
    : AuthorizationDecorator<UnitRequest, UnitResponse, UnitShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Units;

    protected override Task<bool> IsInScope(ScopeFilter filter, Guid Id, CancellationToken cancellationToken)
        => Authorizer.Repository.UnitInScope(filter, Id, cancellationToken);

    protected override int MinimumScope(int securityActionId)
        => securityActionId == SecurityActionIds.Create ? ScopeIds.Tenant : ScopeIds.Own;
}
