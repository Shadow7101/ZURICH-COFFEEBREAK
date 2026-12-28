using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.ModulesDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Security;

[Route("api/modules")]
public class ModulesController(IGenericService<ModuleRequest, ModuleResponse, ModuleShort, Guid> service)
    : KeyedController<ModuleRequest, ModuleResponse, ModuleShort, Guid>(service);
