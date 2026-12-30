using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Orders;

/// <summary>
/// Alcance dos dados do Coffee Break. Os catálogos são globais para quem é interno; o usuário de fornecedor
/// (vinculado em Approver) só alcança o que é do próprio fornecedor, qualquer que seja o escopo do perfil.
/// </summary>
internal static class CoffeeBreakScopes
{
    public static IQueryable<Supplier> VisibleSuppliers(this AppDbContext context, ScopeFilter filter)
        => context.Suppliers.Where(x => !x.IsDeleted
            && (!context.Approvers.Any(a => a.UserId == filter.UserId)
                || context.Approvers.Any(a => a.UserId == filter.UserId && a.SupplierId == x.Id)));

    public static IQueryable<Product> VisibleProducts(this AppDbContext context, ScopeFilter filter)
        => context.Products.Where(x => !x.IsDeleted
            && (!context.Approvers.Any(a => a.UserId == filter.UserId)
                || context.Approvers.Any(a => a.UserId == filter.UserId && a.SupplierId == x.SupplierId)));

    /// <summary>Unidades em que o usuário pode colocar locais e pedidos (por vínculo, não por autoria).</summary>
    public static IQueryable<Unit> AllowedUnits(this AppDbContext context, ScopeFilter filter)
    {
        var units = context.Units.Where(x => !x.IsDeleted && !context.Approvers.Any(a => a.UserId == filter.UserId));
        if (filter.Scope == ScopeIds.Tenant)
            return units;

        var teams = filter.Scope >= ScopeIds.Team;
        var linked = filter.Scope >= ScopeIds.Unit;
        return units.Where(x =>
            (linked && context.UserUnits.Any(m => m.UserId == filter.UserId && m.UnitId == x.Id))
            || (teams && context.Teams.Any(t => !t.IsDeleted && t.UnitId == x.Id
                && context.UserTeams.Any(m => m.UserId == filter.UserId && m.TeamId == t.Id))));
    }

    public static IQueryable<Team> AllowedTeams(this AppDbContext context, ScopeFilter filter)
    {
        var all = context.Teams.Where(x => !x.IsDeleted && !context.Approvers.Any(a => a.UserId == filter.UserId));
        if (filter.Scope == ScopeIds.Tenant)
            return all;

        var teams = filter.Scope >= ScopeIds.Team;
        var linked = filter.Scope >= ScopeIds.Unit;
        return all.Where(x =>
            (teams && context.UserTeams.Any(m => m.UserId == filter.UserId && m.TeamId == x.Id))
            || (linked && context.UserUnits.Any(m => m.UserId == filter.UserId && m.UnitId == x.UnitId)));
    }

    public static IQueryable<EventLocation> VisibleEventLocations(this AppDbContext context, ScopeFilter filter)
    {
        var units = context.AllowedUnits(filter).Select(x => x.Id);
        return context.EventLocations.Where(x => !x.IsDeleted && units.Contains(x.UnitId));
    }

    public static IQueryable<SupplierUnit> VisibleSupplierUnits(this AppDbContext context, ScopeFilter filter)
    {
        var units = context.AllowedUnits(filter).Select(x => x.Id);
        return context.SupplierUnits.Where(x => units.Contains(x.UnitId) && !x.Supplier!.IsDeleted);
    }

    public static IQueryable<Approver> VisibleSupplierUsers(this AppDbContext context, ScopeFilter filter)
        => context.Approvers.Where(x => !context.Approvers.Any(a => a.UserId == filter.UserId)
            && !x.Supplier!.IsDeleted && !x.User!.IsDeleted);

    public static IQueryable<Order> VisibleOrders(this AppDbContext context, ScopeFilter filter)
    {
        var everything = filter.Scope == ScopeIds.Tenant;
        var teams = filter.Scope >= ScopeIds.Team;
        var units = filter.Scope >= ScopeIds.Unit;
        return context.Orders.Where(x => !x.IsDeleted && (
            // Externo: só os do seu fornecedor que já passaram pela aprovação CECO.
            (context.Approvers.Any(a => a.UserId == filter.UserId)
                && context.Approvers.Any(a => a.UserId == filter.UserId && a.SupplierId == x.SupplierId)
                && context.OrderApprovalHistory.Any(h => h.OrderId == x.Id && h.Action == ApprovalAction.ApproveCeco))
            || (!context.Approvers.Any(a => a.UserId == filter.UserId)
                && (everything
                    || x.CreatedById == filter.UserId
                    || (teams && context.UserTeams.Any(m => m.UserId == filter.UserId && m.TeamId == x.TeamId))
                    || (units && context.UserUnits.Any(m => m.UserId == filter.UserId && m.UnitId == x.UnitId))
                    // Quem recebe entregas alcança os aprovados e recebidos de qualquer unidade.
                    || ((x.Status == OrderStatus.Approved || x.Status == OrderStatus.Received)
                        && context.UserRoles.Any(r => r.UserId == filter.UserId && !r.Role!.IsDeleted && r.Role.IsActive
                            && context.Privileges.Any(p => p.RoleId == r.RoleId && !p.IsDeleted && p.IsActive
                                && p.SecurityActionId == SecurityActionIds.Receive && p.Resource!.Url == ResourceKeys.Orders)))))));
    }
}
