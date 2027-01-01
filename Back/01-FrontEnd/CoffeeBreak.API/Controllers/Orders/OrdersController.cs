using CoffeeBreak.API.Security;
using CoffeeBreak.Application.Orders;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Orders;

/// <summary>Pedidos. Não há exclusão: o pedido é cancelado.</summary>
[ApiController]
[Authorize(Policies.PasswordChanged)]
[Produces("application/json")]
[Route("api/orders")]
public class OrdersController(OrderService orders) : ControllerBase
{
    private Guid UserId => User.GetUserId();

    [HttpGet]
    public Task<PagedResult<OrderShort>> GetAll([FromQuery] OrderListRequest request, CancellationToken cancellationToken)
        => orders.GetAll(request, UserId, cancellationToken);

    [HttpGet("{id:guid}")]
    public Task<OrderResponse> GetById(Guid id, CancellationToken cancellationToken) => orders.Get(id, UserId, cancellationToken);

    [HttpGet("{id:guid}/history")]
    public Task<IReadOnlyList<OrderHistoryItem>> History(Guid id, CancellationToken cancellationToken)
        => orders.History(id, UserId, cancellationToken);

    [HttpGet("{id:guid}/pdf")]
    [Produces("application/pdf", "application/problem+json")]
    public async Task<FileContentResult> Pdf(Guid id, CancellationToken cancellationToken)
    {
        var pdf = await orders.Pdf(id, UserId, cancellationToken);
        return File(pdf.Content, "application/pdf", pdf.FileName);
    }

    [HttpPost]
    public async Task<IActionResult> Create(OrderRequest request, CancellationToken cancellationToken)
        => Created(await orders.Create(request, UserId, cancellationToken));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, OrderRequest request, CancellationToken cancellationToken)
    {
        await orders.Update(id, request, UserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/items")]
    public async Task<OrderResponse> AddItem(Guid id, OrderItemRequest request, CancellationToken cancellationToken)
    {
        await orders.AddItem(id, request, UserId, cancellationToken);
        return await orders.Get(id, UserId, cancellationToken);
    }

    [HttpPut("{id:guid}/items/{itemId:guid}")]
    public async Task<OrderResponse> ChangeItem(Guid id, Guid itemId, OrderItemChange request, CancellationToken cancellationToken)
    {
        await orders.ChangeItem(id, itemId, request, UserId, cancellationToken);
        return await orders.Get(id, UserId, cancellationToken);
    }

    [HttpDelete("{id:guid}/items/{itemId:guid}")]
    public async Task<OrderResponse> RemoveItem(Guid id, Guid itemId, OrderCommand command, CancellationToken cancellationToken)
    {
        await orders.RemoveItem(id, itemId, command.Version, UserId, cancellationToken);
        return await orders.Get(id, UserId, cancellationToken);
    }

    [HttpPost("{id:guid}/submit")]
    public async Task<IActionResult> Submit(Guid id, OrderCommand command, CancellationToken cancellationToken)
    {
        await orders.Submit(id, command.Version, UserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, OrderReasonCommand command, CancellationToken cancellationToken)
    {
        await orders.Decide(id, approve: true, command.Reason, command.Version, UserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/receive")]
    public async Task<IActionResult> Receive(Guid id, OrderReasonCommand command, CancellationToken cancellationToken)
    {
        await orders.Receive(id, command.Reason, command.Version, UserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, OrderReasonCommand command, CancellationToken cancellationToken)
    {
        await orders.Decide(id, approve: false, command.Reason, command.Version, UserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, OrderReasonCommand command, CancellationToken cancellationToken)
    {
        await orders.Cancel(id, command.Reason, command.Version, UserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/clone")]
    public async Task<IActionResult> Clone(Guid id, CancellationToken cancellationToken)
        => Created(await orders.Clone(id, UserId, cancellationToken));

    // ---------- Listas de seleção ----------

    [HttpGet("options/units")]
    public Task<IReadOnlyList<OrderOption>> Units(CancellationToken cancellationToken) => orders.UnitOptions(UserId, cancellationToken);

    [HttpGet("options/teams")]
    public Task<IReadOnlyList<OrderOption>> Teams([FromQuery] Guid unitId, CancellationToken cancellationToken)
        => orders.TeamOptions(unitId, UserId, cancellationToken);

    [HttpGet("options/event-locations")]
    public Task<IReadOnlyList<LocationOption>> EventLocations([FromQuery] Guid unitId, CancellationToken cancellationToken)
        => orders.LocationOptions(unitId, UserId, cancellationToken);

    [HttpGet("options/suppliers")]
    public Task<IReadOnlyList<OrderOption>> Suppliers([FromQuery] Guid unitId, CancellationToken cancellationToken)
        => orders.SupplierOptions(unitId, UserId, cancellationToken);

    [HttpGet("options/products/{productId:guid}/image")]
    public async Task<FileContentResult> ProductImage(Guid productId, CancellationToken cancellationToken)
        => this.Image(await orders.ProductImage(productId, UserId, cancellationToken));

    [HttpGet("options/products")]
    public Task<IReadOnlyList<ProductOption>> Products([FromQuery] Guid supplierId, [FromQuery] string? search,
        CancellationToken cancellationToken)
        => orders.ProductOptions(supplierId, search, UserId, cancellationToken);

    private ObjectResult Created(Guid id) => StatusCode(StatusCodes.Status201Created, new { id });
}
