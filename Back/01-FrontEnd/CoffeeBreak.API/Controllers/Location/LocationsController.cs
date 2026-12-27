using CoffeeBreak.API.Security;
using CoffeeBreak.Domain.Interfaces.Repositories.Location;
using CoffeeBreak.Domain.Model.DTO.Location;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Location;

/// <summary>Catálogos de consulta, liberados a qualquer usuário autenticado.</summary>
[ApiController]
[Authorize(Policies.PasswordChanged)]
[Produces("application/json")]
public class LocationsController(ILocationRepository repository) : ControllerBase
{
    [HttpGet("api/countries")]
    public Task<List<CountryItem>> Countries(CancellationToken cancellationToken)
        => repository.GetCountries(cancellationToken);

    [HttpGet("api/states")]
    public Task<List<StateItem>> States([FromQuery] int? countryId, CancellationToken cancellationToken)
        => repository.GetStates(countryId, cancellationToken);
}
