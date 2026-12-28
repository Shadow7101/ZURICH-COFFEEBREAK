using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Calendar;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Calendar;

[Route("api/holidays")]
public class HolidaysController(IGenericService<HolidayRequest, HolidayResponse, HolidayShort, Guid> service)
    : KeyedController<HolidayRequest, HolidayResponse, HolidayShort, Guid>(service);
