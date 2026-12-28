using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.PrivilegesDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Security;

[Route("api/privileges")]
public class PrivilegesController(IGenericService<PrivilegeRequest, PrivilegeResponse, PrivilegeShort, Guid> service)
    : KeyedController<PrivilegeRequest, PrivilegeResponse, PrivilegeShort, Guid>(service);
