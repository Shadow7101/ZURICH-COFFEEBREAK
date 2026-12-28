using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.TeamsDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Security;

public interface ITeamsRepository : IGenericRepository<TeamRequest, TeamResponse, TeamShort>
{

}
