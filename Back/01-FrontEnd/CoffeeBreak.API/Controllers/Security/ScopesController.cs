using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.ScopesDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Security;

[Route("api/scopes")]
public class ScopesController(IGenericService<ScopeRequest, ScopeResponse, ScopeShort, int> service)
    : KeyedController<ScopeRequest, ScopeResponse, ScopeShort, int>(service);
