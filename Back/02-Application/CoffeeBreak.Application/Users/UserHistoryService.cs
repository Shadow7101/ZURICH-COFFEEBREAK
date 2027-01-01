using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Repositories.Users;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Users;

/// <summary>Ver o histórico exige o mesmo que ver o cadastro: consultar usuários, com a conta ao alcance.</summary>
public class UserHistoryService(IUsersRepository repository, Authorizer authorizer)
{
    public async Task<IReadOnlyList<ChangeHistoryItem>> Get(Guid id, Guid currentUserId, CancellationToken cancellationToken)
    {
        var permission = await authorizer.Require(currentUserId, ResourceKeys.Users, SecurityActionIds.Read, cancellationToken);
        if (!await authorizer.Repository.UserInScope(permission.ToFilter(), id, cancellationToken))
            throw new NotFoundException("Registro não encontrado.");

        return await repository.History(id, cancellationToken);
    }
}
