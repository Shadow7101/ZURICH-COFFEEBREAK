using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.UserTeamsDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Users;

public interface IUserTeamsRepository : IGenericRepository<UserTeamRequest, UserTeamResponse, UserTeamShort, UserTeamKey>
{

}
