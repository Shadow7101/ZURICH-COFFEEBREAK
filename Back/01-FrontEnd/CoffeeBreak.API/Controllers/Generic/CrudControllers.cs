using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.API.Security;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Generic;

/// <summary>Listagem e inclusão. A autorização por privilégio acontece nos decorators dos serviços.</summary>
[ApiController]
[Authorize(Policies.PasswordChanged)]
[Produces("application/json")]
public abstract class CrudController<TRequest, TResponse, TShort, TKey>(IGenericService<TRequest, TResponse, TShort, TKey> service)
    : ControllerBase where TRequest : class
{
    protected IGenericService<TRequest, TResponse, TShort, TKey> Service { get; } = service;
    protected Guid CurrentUserId => User.GetUserId();

    [HttpGet]
    public virtual Task<PagedResult<TShort>> GetAll([FromQuery] PageRequest paging, CancellationToken cancellationToken)
        => List(paging, null, cancellationToken);

    [HttpPost]
    public async Task<IActionResult> Create(TRequest request, CancellationToken cancellationToken)
    {
        var id = await Service.Create(request, CurrentUserId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new { id });
    }

    protected Task<PagedResult<TShort>> List(PageRequest paging, Guid? linkedId, CancellationToken cancellationToken,
        int? linkedCode = null)
        => Service.GetAll(new ListQuery(paging.Page, paging.PageSize, paging.Search)
            { LinkedId = linkedId, LinkedCode = linkedCode, Sort = paging.Sort, Descending = paging.Descending },
            CurrentUserId, cancellationToken);

    protected async Task<ActionResult<TResponse>> Read(TKey key, CancellationToken cancellationToken)
    {
        var item = await Service.GetById(key, CurrentUserId, cancellationToken);
        return item == null ? NotFound() : item;
    }

    protected async Task<IActionResult> Change(TKey key, TRequest request, CancellationToken cancellationToken)
    {
        await Service.Update(key, request, CurrentUserId, cancellationToken);
        return NoContent();
    }

    protected async Task<IActionResult> Remove(TKey key, CancellationToken cancellationToken)
    {
        await Service.Delete(key, CurrentUserId, cancellationToken);
        return NoContent();
    }
}

/// <summary>Recursos de chave simples: api/recurso/{id}.</summary>
public abstract class KeyedController<TRequest, TResponse, TShort, TKey>(IGenericService<TRequest, TResponse, TShort, TKey> service)
    : CrudController<TRequest, TResponse, TShort, TKey>(service) where TRequest : class
{
    [HttpGet("{id}")]
    public Task<ActionResult<TResponse>> GetById(TKey id, CancellationToken cancellationToken) => Read(id, cancellationToken);

    [HttpPut("{id}")]
    public Task<IActionResult> Update(TKey id, TRequest request, CancellationToken cancellationToken) => Change(id, request, cancellationToken);

    [HttpDelete("{id}")]
    public Task<IActionResult> Delete(TKey id, CancellationToken cancellationToken) => Remove(id, cancellationToken);
}
