using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Location;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Location;

[Route("api/countries")]
public class CountriesController(IGenericService<CountryRequest, CountryResponse, CountryShort, int> service)
    : KeyedController<CountryRequest, CountryResponse, CountryShort, int>(service);
