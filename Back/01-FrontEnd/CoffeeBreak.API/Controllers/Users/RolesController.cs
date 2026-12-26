using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Users;

[Route("api/roles")]
public class RolesController(IGenericService<RoleRequest, RoleResponse, RoleShort, Guid> service)
    : KeyedController<RoleRequest, RoleResponse, RoleShort, Guid>(service);
