using CoffeeBreak.Domain.Model.Entities.Menu;
using System.Linq.Expressions;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories;

/// <summary>
/// Única definição do que cada escopo alcança, sempre traduzida para SQL. A listagem e a verificação por id usam
/// as mesmas consultas. Cumulativo: Own = o que o usuário criou (e ele mesmo);
/// Team = + suas equipes; Unit = + suas unidades; Tenant = tudo.
/// </summary>
internal static class ScopeQueries
{
    /// <summary>Unidades em que o usuário pode colocar registros (vínculo real, não autoria).</summary>
    public static IQueryable<Unit> ReachableUnits(this AppDbContext context, ScopeFilter filter)
    {
        var units = context.Units.Where(x => !x.IsDeleted);
        return filter.Scope switch
        {
            ScopeIds.Tenant => units,
            ScopeIds.Unit => units.Where(x => context.UserUnits.Any(m => m.UserId == filter.UserId && m.UnitId == x.Id)),
            _ => units.Where(x => false)
        };
    }

    public static IQueryable<Team> ReachableTeams(this AppDbContext context, ScopeFilter filter)
    {
        var teams = context.Teams.Where(x => !x.IsDeleted);
        return filter.Scope switch
        {
            ScopeIds.Tenant => teams,
            ScopeIds.Unit => teams.Where(x => context.UserTeams.Any(m => m.UserId == filter.UserId && m.TeamId == x.Id)
                || context.UserUnits.Any(m => m.UserId == filter.UserId && m.UnitId == x.UnitId)),
            ScopeIds.Team => teams.Where(x => context.UserTeams.Any(m => m.UserId == filter.UserId && m.TeamId == x.Id)),
            _ => teams.Where(x => false)
        };
    }

    public static IQueryable<Unit> VisibleUnits(this AppDbContext context, ScopeFilter filter)
    {
        var units = context.Units.Where(x => !x.IsDeleted);
        if (filter.Scope == ScopeIds.Tenant)
            return units;

        var members = context.Members(filter);
        var reachable = context.ReachableUnits(filter).Select(x => x.Id);
        var ofMyTeams = context.Teams.Where(t => false).Select(t => t.UnitId);
        if (filter.Scope >= ScopeIds.Team)
            ofMyTeams = context.Teams
                .Where(t => !t.IsDeleted && context.UserTeams.Any(m => m.UserId == filter.UserId && m.TeamId == t.Id))
                .Select(t => t.UnitId);

        return units.Where(x => members.Contains(x.CreatedById) || reachable.Contains(x.Id) || ofMyTeams.Contains(x.Id));
    }

    public static IQueryable<Team> VisibleTeams(this AppDbContext context, ScopeFilter filter)
    {
        var teams = context.Teams.Where(x => !x.IsDeleted);
        if (filter.Scope == ScopeIds.Tenant)
            return teams;

        var members = context.Members(filter);
        var reachable = context.ReachableTeams(filter).Select(x => x.Id);
        return teams.Where(x => members.Contains(x.CreatedById) || reachable.Contains(x.Id));
    }

    public static IQueryable<Module> VisibleModules(this AppDbContext context, ScopeFilter filter)
        => context.CreatedInScope(context.Modules, filter);

    public static IQueryable<Resource> VisibleResources(this AppDbContext context, ScopeFilter filter)
        => context.CreatedInScope(context.Resources, filter);

    public static IQueryable<Privilege> VisiblePrivileges(this AppDbContext context, ScopeFilter filter)
        => context.CreatedInScope(context.Privileges, filter);

    public static IQueryable<Role> VisibleRoles(this AppDbContext context, ScopeFilter filter)
        => context.CreatedInScope(context.Roles, filter);

    public static IQueryable<User> VisibleUsers(this AppDbContext context, ScopeFilter filter)
    {
        var users = context.Users.Where(x => !x.IsDeleted);
        if (filter.Scope == ScopeIds.Tenant)
            return users;

        var members = context.Members(filter);
        return users.Where(x => members.Contains(x.Id) || x.CreatedById == filter.UserId);
    }

    public static IQueryable<UserRole> VisibleUserRoles(this AppDbContext context, ScopeFilter filter)
    {
        var users = context.VisibleUsers(filter).Select(x => x.Id);
        return context.UserRoles.Where(x => users.Contains(x.UserId));
    }

    public static IQueryable<UserTeam> VisibleUserTeams(this AppDbContext context, ScopeFilter filter)
    {
        var users = context.VisibleUsers(filter).Select(x => x.Id);
        return context.UserTeams.Where(x => users.Contains(x.UserId));
    }

    public static IQueryable<UserUnit> VisibleUserUnits(this AppDbContext context, ScopeFilter filter)
    {
        var users = context.VisibleUsers(filter).Select(x => x.Id);
        return context.UserUnits.Where(x => users.Contains(x.UserId));
    }

    public static IQueryable<UserToken> VisibleTokens(this AppDbContext context, ScopeFilter filter)
    {
        var users = context.VisibleUsers(filter).Select(x => x.Id);
        return context.UserTokens.Where(x => x.UserId != null && users.Contains(x.UserId.Value));
    }

    /// <summary>Executa somente a contagem e a página pedida.</summary>
    public static async Task<PagedResult<T>> ToPage<T>(this IQueryable<T> ordered, ListQuery query, CancellationToken cancellationToken)
    {
        var total = await ordered.CountAsync(cancellationToken);
        var items = await ordered.SortedBy(query).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(cancellationToken);
        return new PagedResult<T> { Items = items, Page = query.Page, PageSize = query.PageSize, TotalCount = total };
    }

    /// <summary>
    /// Troca a ordem padrão pela pedida na consulta. Só ordena por um campo que a projeção preenche,
    /// e desempata pelos ids para a paginação não repetir nem pular registros.
    /// </summary>
    private static IQueryable<T> SortedBy<T>(this IQueryable<T> items, ListQuery query)
    {
        if (query.SortProperty<T>() is not { } property
            || items.Expression is not MethodCallExpression { Method.Name: nameof(Queryable.Select), Arguments: [_, var argument] }
            || argument is not UnaryExpression { Operand: LambdaExpression { Body: MemberInitExpression projection } })
            return items;

        var fields = projection.Bindings.Select(x => x.Member.Name).ToList();
        if (!fields.Contains(property))
            return items;

        var sorted = items.OrderByField(property, query.Descending ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy));
        foreach (var id in fields.Where(x => x != property && x.EndsWith("Id", StringComparison.Ordinal)))
            sorted = sorted.OrderByField(id, nameof(Queryable.ThenBy));
        return sorted;
    }

    private static IQueryable<T> OrderByField<T>(this IQueryable<T> items, string field, string method)
    {
        var item = Expression.Parameter(typeof(T));
        var selector = Expression.Lambda(Expression.Property(item, field), item);
        return items.Provider.CreateQuery<T>(Expression.Call(typeof(Queryable), method,
            [typeof(T), selector.ReturnType], items.Expression, Expression.Quote(selector)));
    }

    /// <summary>O próprio usuário mais os colegas de equipe (Team) e de unidade (Unit).</summary>
    private static IQueryable<Guid> Members(this AppDbContext context, ScopeFilter filter)
    {
        var teams = context.ReachableTeams(filter).Select(x => x.Id);
        var units = context.ReachableUnits(filter).Select(x => x.Id);
        return context.Users
            .Where(u => u.Id == filter.UserId
                || context.UserTeams.Any(m => m.UserId == u.Id && teams.Contains(m.TeamId))
                || context.UserUnits.Any(m => m.UserId == u.Id && units.Contains(m.UnitId)))
            .Select(u => u.Id);
    }

    private static IQueryable<T> CreatedInScope<T>(this AppDbContext context, IQueryable<T> set, ScopeFilter filter)
        where T : BaseEntity
    {
        var query = set.Where(x => !x.IsDeleted);
        if (filter.Scope == ScopeIds.Tenant)
            return query;

        var members = context.Members(filter);
        return query.Where(x => members.Contains(x.CreatedById));
    }
}
