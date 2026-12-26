using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.ScopesDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Security;

public class ScopesServiceAuthorization(
    IGenericService<ScopeRequest, ScopeResponse, ScopeShort, int> inner, Authorizer authorizer)
    : AuthorizationDecorator<ScopeRequest, ScopeResponse, ScopeShort, int>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Scopes;

    protected override Task CheckCreate(Permission permission, ScopeRequest request, CancellationToken cancellationToken)
        => OnlyAdministrator(permission);

    protected override Task CheckUpdate(Permission permission, int Id, ScopeRequest request, CancellationToken cancellationToken)
        => OnlyAdministrator(permission);

    protected override Task CheckDelete(Permission permission, int Id, CancellationToken cancellationToken)
        => OnlyAdministrator(permission);

    private static Task OnlyAdministrator(Permission permission)
    {
        Authorizer.Ensure(permission.IsAdministrator);
        return Task.CompletedTask;
    }
}
