using CoffeeBreak.Application.Common;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Security.Authorization;

/// <summary>
/// Confere o privilégio e o alcance em toda chamada. Também recusa usuário inativo ou excluído.
/// Cada entidade informa o recurso e acrescenta apenas as regras que são só dela.
/// </summary>
public abstract class AuthorizationDecorator<TRequest, TResponse, TShort, TKey>(
    IGenericService<TRequest, TResponse, TShort, TKey> inner, Authorizer authorizer)
    : ServiceDecorator<TRequest, TResponse, TShort, TKey>(inner) where TRequest : class
{
    protected Authorizer Authorizer { get; } = authorizer;

    /// <summary>Url do recurso, uma de ResourceKeys.</summary>
    protected abstract string Resource { get; }

    /// <summary>O registro está ao alcance do usuário? Catálogos globais não têm restrição.</summary>
    protected virtual Task<bool> IsInScope(ScopeFilter filter, TKey Id, CancellationToken cancellationToken)
        => Task.FromResult(true);

    /// <summary>Menor escopo que permite a ação.</summary>
    protected virtual int MinimumScope(int securityActionId) => ScopeIds.Own;

    protected virtual Task CheckCreate(Permission permission, TRequest request, CancellationToken cancellationToken)
        => Task.CompletedTask;

    protected virtual Task CheckUpdate(Permission permission, TKey Id, TRequest request, CancellationToken cancellationToken)
        => Task.CompletedTask;

    protected virtual Task CheckDelete(Permission permission, TKey Id, CancellationToken cancellationToken)
        => Task.CompletedTask;

    public override async Task<PagedResult<TShort>> GetAll(ListQuery query, Guid currentUserId, CancellationToken cancellationToken)
    {
        var permission = await Require(currentUserId, SecurityActionIds.List, cancellationToken);
        return await base.GetAll(query with { Scope = permission.ToFilter() }, currentUserId, cancellationToken);
    }

    public override async Task<TResponse?> GetById(TKey Id, Guid currentUserId, CancellationToken cancellationToken)
    {
        var permission = await Require(currentUserId, SecurityActionIds.Read, cancellationToken);
        if (!await IsInScope(permission.ToFilter(), Id, cancellationToken))
            return default; // fora do alcance é indistinguível de inexistente

        return await base.GetById(Id, currentUserId, cancellationToken);
    }

    public override async Task<TKey> Create(TRequest request, Guid currentUserId, CancellationToken cancellationToken)
    {
        var permission = await Require(currentUserId, SecurityActionIds.Create, cancellationToken);
        await CheckCreate(permission, request, cancellationToken);
        return await base.Create(request, currentUserId, cancellationToken);
    }

    public override async Task Update(TKey Id, TRequest request, Guid currentUserId, CancellationToken cancellationToken)
    {
        var permission = await Require(currentUserId, SecurityActionIds.Update, cancellationToken);
        permission.EnsureReachable(await IsInScope(permission.ToFilter(), Id, cancellationToken));
        await CheckUpdate(permission, Id, request, cancellationToken);
        await base.Update(Id, request, currentUserId, cancellationToken);
    }

    public override async Task Delete(TKey Id, Guid currentUserId, CancellationToken cancellationToken)
    {
        var permission = await Require(currentUserId, SecurityActionIds.Delete, cancellationToken);
        permission.EnsureReachable(await IsInScope(permission.ToFilter(), Id, cancellationToken));
        await CheckDelete(permission, Id, cancellationToken);
        await base.Delete(Id, currentUserId, cancellationToken);
    }

    private Task<Permission> Require(Guid userId, int securityActionId, CancellationToken cancellationToken)
        => Authorizer.Require(userId, Resource, securityActionId, cancellationToken, MinimumScope(securityActionId));
}
