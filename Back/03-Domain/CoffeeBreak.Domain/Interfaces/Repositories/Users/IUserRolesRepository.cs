using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.UserRolesDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Users;

public interface IUserRolesRepository : IGenericRepository<UserRoleRequest, UserRoleResponse, UserRoleShort, UserRoleKey>
{

}
