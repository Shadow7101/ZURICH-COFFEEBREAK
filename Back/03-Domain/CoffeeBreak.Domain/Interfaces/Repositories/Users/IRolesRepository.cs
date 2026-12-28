using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Users;

public interface IRolesRepository : IGenericRepository<RoleRequest, RoleResponse, RoleShort>
{

}
