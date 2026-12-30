using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Users;

[Route("api/roles")]
public class RolesController(IGenericService<RoleRequest, RoleResponse, RoleShort, Guid> service)
    : KeyedController<RoleRequest, RoleResponse, RoleShort, Guid>(service)
{
    // A listagem daqui aceita filtro; a da base deixa de ser uma ação para a rota não ficar ambígua.
    [NonAction]
    public override Task<PagedResult<RoleShort>> GetAll(PageRequest paging, CancellationToken cancellationToken)
        => base.GetAll(paging, cancellationToken);

    [HttpGet]
    public Task<PagedResult<RoleShort>> GetFiltered([FromQuery] PageRequest paging, [FromQuery] Guid[] roleTagId,
        CancellationToken cancellationToken)
        => Service.GetAll(new ListQuery(paging.Page, paging.PageSize, paging.Search)
            { RoleTagIds = roleTagId, Sort = paging.Sort, Descending = paging.Descending },
            CurrentUserId, cancellationToken);
}
