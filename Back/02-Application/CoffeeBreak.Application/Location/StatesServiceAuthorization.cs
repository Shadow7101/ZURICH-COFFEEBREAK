using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Location;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Location;

public class StatesServiceAuthorization(
    IGenericService<StateRequest, StateResponse, StateShort, int> inner, Authorizer authorizer)
    : AuthorizationDecorator<StateRequest, StateResponse, StateShort, int>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.States;

    /// <summary>Catálogo global, sem dono: gravar exige o escopo de todos os registros.</summary>
    protected override int MinimumScope(int securityActionId)
        => securityActionId is SecurityActionIds.Create or SecurityActionIds.Update or SecurityActionIds.Delete
            ? ScopeIds.Tenant
            : ScopeIds.Own;
}
