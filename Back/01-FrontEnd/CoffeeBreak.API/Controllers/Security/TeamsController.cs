using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.TeamsDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Security;

[Route("api/teams")]
public class TeamsController(IGenericService<TeamRequest, TeamResponse, TeamShort, Guid> service)
    : KeyedController<TeamRequest, TeamResponse, TeamShort, Guid>(service);
