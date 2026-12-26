using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.API.Security;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.UserTokensDTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Users;

/// <summary>
/// Somente consulta e revogação. Tokens são emitidos apenas pela autenticação:
/// criar ou alterar um token por aqui permitiria entrar como outro usuário.
/// </summary>
[ApiController]
[Authorize(Policies.PasswordChanged)]
[Route("api/user-tokens")]
[Produces("application/json")]
public class UserTokensController(
    IGenericService<UserTokenRequest, UserTokenResponse, UserTokenShort, Guid> service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<UserTokenShort>> GetAll([FromQuery] PageRequest paging, CancellationToken cancellationToken)
        => service.GetAll(new ListQuery(paging.Page, paging.PageSize, paging.Search)
            { Sort = paging.Sort, Descending = paging.Descending }, User.GetUserId(), cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserTokenResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await service.GetById(id, User.GetUserId(), cancellationToken);
        return item == null ? NotFound() : item;
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken cancellationToken)
    {
        await service.Delete(id, User.GetUserId(), cancellationToken);
        return NoContent();
    }
}
