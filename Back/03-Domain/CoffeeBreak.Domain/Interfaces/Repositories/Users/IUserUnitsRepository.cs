using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.UserUnitsDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Users;

public interface IUserUnitsRepository : IGenericRepository<UserUnitRequest, UserUnitResponse, UserUnitShort, UserUnitKey>
{

}
