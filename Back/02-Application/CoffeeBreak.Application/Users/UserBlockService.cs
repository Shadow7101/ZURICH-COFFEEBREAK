using CoffeeBreak.Application.Common;
using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Repositories.Users;
using CoffeeBreak.Domain.Interfaces.Services.Users;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Users;

/// <summary>
/// Exige o privilégio de alterar usuários, o alcance sobre a conta e que ela não tenha mais direitos
/// que os de quem bloqueia.
/// </summary>
public class UserBlockService(IUsersRepository repository, Authorizer authorizer, DataCache cache) : IUserBlockService
{
    public Task Block(Guid Id, Guid currentUserId, CancellationToken cancellationToken)
        => SetActive(Id, false, currentUserId, cancellationToken);

    public Task Unblock(Guid Id, Guid currentUserId, CancellationToken cancellationToken)
        => SetActive(Id, true, currentUserId, cancellationToken);

    private async Task SetActive(Guid Id, bool active, Guid currentUserId, CancellationToken cancellationToken)
    {
        var permission = await authorizer.Require(currentUserId, ResourceKeys.Users, SecurityActionIds.Update, cancellationToken);
        permission.EnsureReachable(await authorizer.Repository.UserInScope(permission.ToFilter(), Id, cancellationToken));
        await authorizer.EnsureCanManageUser(permission, Id, cancellationToken);
        if (Id == currentUserId)
            throw new BusinessException("Não é possível bloquear ou desbloquear a própria conta.");

        await cache.Write(() => repository.SetActive(Id, active, currentUserId, cancellationToken));
    }
}
