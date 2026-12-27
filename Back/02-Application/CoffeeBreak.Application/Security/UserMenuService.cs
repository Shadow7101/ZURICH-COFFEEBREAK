using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Interfaces.Services.Security;
using CoffeeBreak.Domain.Model.DTO.Security.Access;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Security;

/// <summary>Usa as mesmas regras da autorização, e por isso também não guarda nada em cache.</summary>
public class UserMenuService(IAccessRepository repository, ICoffeeBreakAccess coffeeBreak) : IUserMenuService
{
    public async Task<UserMenuResponse> Get(Guid currentUserId, CancellationToken cancellationToken)
    {
        var access = await repository.GetAccess(currentUserId, cancellationToken)
            ?? throw new ForbiddenException("Você não tem permissão para esta operação.");
        var resources = await repository.GetActiveResources(cancellationToken);
        var actions = await repository.GetSecurityActionIds(cancellationToken);

        var permissions = (
            from resource in resources
            from action in actions
            let scope = access.ScopeFor(resource.Url, action)
            where scope > ScopeIds.None
            select new PermissionItem(resource.Id, resource.Url, action, scope)).ToList();

        // Só entra no menu o recurso que o usuário pode listar.
        var menu = resources
            .Where(r => r.IsMenu && access.ScopeFor(r.Url, SecurityActionIds.List) > ScopeIds.None)
            .Select(r => new MenuItem(r.Id, r.ParentId, r.Module, r.Name, r.Url, r.Icon ?? string.Empty, r.ModuleIcon ?? string.Empty))
            .ToList();

        return new UserMenuResponse(access.IsAdministrator, menu, permissions,
            await coffeeBreak.IsSupplierUser(currentUserId, cancellationToken));
    }
}
