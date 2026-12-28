using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Security.ResourcesDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Security;

[Route("api/resources")]
public class ResourcesController(IGenericService<ResourceRequest, ResourceResponse, ResourceShort, Guid> service)
    : KeyedController<ResourceRequest, ResourceResponse, ResourceShort, Guid>(service)
{
    // A listagem daqui aceita filtro; a da base deixa de ser uma ação para a rota não ficar ambígua.
    [NonAction]
    public override Task<PagedResult<ResourceShort>> GetAll(PageRequest paging, CancellationToken cancellationToken)
        => base.GetAll(paging, cancellationToken);

    [HttpGet]
    public Task<PagedResult<ResourceShort>> GetFiltered([FromQuery] PageRequest paging, [FromQuery] Guid? moduleId,
        CancellationToken cancellationToken)
        => List(paging, moduleId, cancellationToken);
}
