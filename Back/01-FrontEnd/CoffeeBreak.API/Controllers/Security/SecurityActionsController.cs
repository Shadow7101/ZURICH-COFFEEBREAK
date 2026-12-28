using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.SecurityActionsDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Security;

[Route("api/security-actions")]
public class SecurityActionsController(IGenericService<SecurityActionRequest, SecurityActionResponse, SecurityActionShort, int> service)
    : KeyedController<SecurityActionRequest, SecurityActionResponse, SecurityActionShort, int>(service);
