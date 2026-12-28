using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.ScopesDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Security;

public interface IScopesRepository : IGenericRepository<ScopeRequest, ScopeResponse, ScopeShort, int>
{

}
