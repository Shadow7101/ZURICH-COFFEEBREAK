using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.SecurityActionsDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Security;

public interface ISecurityActionsRepository : IGenericRepository<SecurityActionRequest, SecurityActionResponse, SecurityActionShort, int>
{

}
