using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Location;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Location;

[Route("api/states")]
public class StatesController(IGenericService<StateRequest, StateResponse, StateShort, int> service)
    : KeyedController<StateRequest, StateResponse, StateShort, int>(service)
{
    // A listagem daqui aceita filtro; a da base deixa de ser uma ação para a rota não ficar ambígua.
    [NonAction]
    public override Task<PagedResult<StateShort>> GetAll(PageRequest paging, CancellationToken cancellationToken)
        => base.GetAll(paging, cancellationToken);

    [HttpGet]
    public Task<PagedResult<StateShort>> GetFiltered([FromQuery] PageRequest paging, [FromQuery] int? countryId,
        CancellationToken cancellationToken)
        => List(paging, null, cancellationToken, countryId);
}
