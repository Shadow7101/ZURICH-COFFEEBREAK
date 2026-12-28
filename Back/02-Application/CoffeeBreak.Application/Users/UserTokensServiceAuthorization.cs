using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Users.UserTokensDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Users;

public class UserTokensServiceAuthorization(
    IGenericService<UserTokenRequest, UserTokenResponse, UserTokenShort, Guid> inner, Authorizer authorizer)
    : AuthorizationDecorator<UserTokenRequest, UserTokenResponse, UserTokenShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.UserTokens;

    protected override Task<bool> IsInScope(ScopeFilter filter, Guid Id, CancellationToken cancellationToken)
        => Authorizer.Repository.TokenInScope(filter, Id, cancellationToken);

    protected override Task CheckCreate(Permission permission, UserTokenRequest request, CancellationToken cancellationToken)
        => Authorizer.EnsureCanManageUser(permission, request.UserId, cancellationToken);

    protected override async Task CheckUpdate(Permission permission, Guid Id, UserTokenRequest request, CancellationToken cancellationToken)
    {
        await EnsureCanManageToken(permission, Id, cancellationToken);
        await Authorizer.EnsureCanManageUser(permission, request.UserId, cancellationToken);
    }

    protected override Task CheckDelete(Permission permission, Guid Id, CancellationToken cancellationToken)
        => EnsureCanManageToken(permission, Id, cancellationToken);

    private async Task EnsureCanManageToken(Permission permission, Guid tokenId, CancellationToken cancellationToken)
    {
        var userId = await Authorizer.Repository.GetTokenUserId(tokenId, cancellationToken);
        if (userId != null)
            await Authorizer.EnsureCanManageUser(permission, userId.Value, cancellationToken);
    }
}
