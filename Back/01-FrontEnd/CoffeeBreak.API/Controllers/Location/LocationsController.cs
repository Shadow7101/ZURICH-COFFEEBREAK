using CoffeeBreak.API.Security;
using CoffeeBreak.Domain.Interfaces.Repositories.Location;
using CoffeeBreak.Domain.Model.DTO.Location;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Location;

/// <summary>Listas completas para as caixas de seleção, liberadas a qualquer usuário autenticado.</summary>
[ApiController]
[Authorize(Policies.PasswordChanged)]
[Produces("application/json")]
public class LocationsController(ILocationRepository repository) : ControllerBase
{
    [HttpGet("api/lookups/countries")]
    public Task<List<CountryItem>> Countries(CancellationToken cancellationToken)
        => repository.GetCountries(cancellationToken);

    [HttpGet("api/lookups/states")]
    public Task<List<StateItem>> States([FromQuery] int? countryId, CancellationToken cancellationToken)
        => repository.GetStates(countryId, cancellationToken);
}
