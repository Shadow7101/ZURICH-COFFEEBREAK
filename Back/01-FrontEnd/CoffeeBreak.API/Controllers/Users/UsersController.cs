using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.API.Security;
using CoffeeBreak.Application.Users;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Interfaces.Services.Users;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Users;

[Route("api/users")]
public class UsersController(IGenericService<UserRequest, UserResponse, UserShort, Guid> service, IUserBlockService blocking,
    UserHistoryService history)
    : KeyedController<UserRequest, UserResponse, UserShort, Guid>(service)
{
    [HttpGet("{id:guid}/history")]
    public Task<IReadOnlyList<ChangeHistoryItem>> History(Guid id, CancellationToken cancellationToken)
        => history.Get(id, CurrentUserId, cancellationToken);

    [HttpPost("{id:guid}/block")]
    public async Task<IActionResult> Block(Guid id, CancellationToken cancellationToken)
    {
        await blocking.Block(id, CurrentUserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/unblock")]
    public async Task<IActionResult> Unblock(Guid id, CancellationToken cancellationToken)
    {
        await blocking.Unblock(id, CurrentUserId, cancellationToken);
        return NoContent();
    }
}
