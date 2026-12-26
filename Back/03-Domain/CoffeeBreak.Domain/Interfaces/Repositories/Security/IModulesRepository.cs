using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.ModulesDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Security;

public interface IModulesRepository : IGenericRepository<ModuleRequest, ModuleResponse, ModuleShort>
{

}
