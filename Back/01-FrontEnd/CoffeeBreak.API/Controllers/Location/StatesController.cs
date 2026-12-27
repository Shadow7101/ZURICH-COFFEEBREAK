using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Location;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Location;

[Route("api/states")]
public class StatesController(IGenericService<StateRequest, StateResponse, StateShort, int> service)
    : KeyedController<StateRequest, StateResponse, StateShort, int>(service);
