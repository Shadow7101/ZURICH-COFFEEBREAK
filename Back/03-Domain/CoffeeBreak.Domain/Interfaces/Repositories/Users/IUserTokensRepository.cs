using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.UserTokensDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Users;

public interface IUserTokensRepository : IGenericRepository<UserTokenRequest, UserTokenResponse, UserTokenShort>
{

}
