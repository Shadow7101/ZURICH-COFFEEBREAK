using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Security;

public interface IUnitsRepository : IGenericRepository<UnitRequest, UnitResponse, UnitShort>
{

}
