using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Security;

[Route("api/units")]
public class UnitsController(IGenericService<UnitRequest, UnitResponse, UnitShort, Guid> service)
    : KeyedController<UnitRequest, UnitResponse, UnitShort, Guid>(service);
