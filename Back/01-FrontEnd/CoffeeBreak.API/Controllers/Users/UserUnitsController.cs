using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.UserUnitsDTO;
using CoffeeBreak.Domain.Model.DTO.Common;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Users;

[Route("api/user-units")]
public class UserUnitsController(IGenericService<UserUnitRequest, UserUnitResponse, UserUnitShort, UserUnitKey> service)
    : CrudController<UserUnitRequest, UserUnitResponse, UserUnitShort, UserUnitKey>(service)
{
    // A listagem daqui aceita filtro; a da base deixa de ser uma ação para a rota não ficar ambígua.
    [NonAction]
    public override Task<PagedResult<UserUnitShort>> GetAll(PageRequest paging, CancellationToken cancellationToken)
        => base.GetAll(paging, cancellationToken);

    [HttpGet]
    public Task<PagedResult<UserUnitShort>> GetFiltered([FromQuery] PageRequest paging, [FromQuery] Guid? unitId,
        CancellationToken cancellationToken)
        => List(paging, unitId, cancellationToken);

    [HttpGet("{userId:guid}/{unitId:guid}")]
    public Task<ActionResult<UserUnitResponse>> GetById(Guid userId, Guid unitId, CancellationToken cancellationToken)
        => Read(new(userId, unitId), cancellationToken);

    [HttpPut("{userId:guid}/{unitId:guid}")]
    public Task<IActionResult> Update(Guid userId, Guid unitId, UserUnitRequest request, CancellationToken cancellationToken)
        => Change(new(userId, unitId), request, cancellationToken);

    [HttpDelete("{userId:guid}/{unitId:guid}")]
    public Task<IActionResult> Delete(Guid userId, Guid unitId, CancellationToken cancellationToken)
        => Remove(new(userId, unitId), cancellationToken);
}
