using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Users;

public interface IUsersRepository : IGenericRepository<UserRequest, UserResponse, UserShort>
{
    Task SetActive(Guid Id, bool active, Guid updatedById, CancellationToken cancellationToken);
    Task<IReadOnlyList<global::CoffeeBreak.Domain.Model.DTO.Common.ChangeHistoryItem>> History(Guid Id, CancellationToken cancellationToken);
}
