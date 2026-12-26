using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.PrivilegesDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Security;

public interface IPrivilegesRepository : IGenericRepository<PrivilegeRequest, PrivilegeResponse, PrivilegeShort>
{

}
