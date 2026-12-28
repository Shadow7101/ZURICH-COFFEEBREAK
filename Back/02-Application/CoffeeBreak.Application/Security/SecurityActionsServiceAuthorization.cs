using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.SecurityActionsDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Security;

public class SecurityActionsServiceAuthorization(
    IGenericService<SecurityActionRequest, SecurityActionResponse, SecurityActionShort, int> inner, Authorizer authorizer)
    : AuthorizationDecorator<SecurityActionRequest, SecurityActionResponse, SecurityActionShort, int>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.SecurityActions;

    protected override Task CheckCreate(Permission permission, SecurityActionRequest request, CancellationToken cancellationToken)
        => OnlyAdministrator(permission);

    protected override Task CheckUpdate(Permission permission, int Id, SecurityActionRequest request, CancellationToken cancellationToken)
        => OnlyAdministrator(permission);

    protected override Task CheckDelete(Permission permission, int Id, CancellationToken cancellationToken)
        => OnlyAdministrator(permission);

    private static Task OnlyAdministrator(Permission permission)
    {
        Authorizer.Ensure(permission.IsAdministrator);
        return Task.CompletedTask;
    }
}
