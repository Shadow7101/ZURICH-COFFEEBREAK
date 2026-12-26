using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Security.Access;
using CoffeeBreak.Domain.Model.DTO.Users.UserRolesDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UserTeamsDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UserUnitsDTO;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Security;

/// <summary>
/// Direitos do usuário e verificações de alcance. As regras de escopo estão em ScopeQueries.
/// </summary>
public class AccessRepository : IAccessRepository
{
    private readonly AppDbContext _context;
    public AccessRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<UserAccess?> GetAccess(Guid userId, CancellationToken cancellationToken)
    {
        var active = await _context.Users.AnyAsync(x => x.Id == userId && x.IsActive && !x.IsDeleted, cancellationToken);
        return active ? await GetTargetAccess(userId, cancellationToken) : null;
    }

    public async Task<UserAccess?> GetTargetAccess(Guid userId, CancellationToken cancellationToken)
    {
        if (!await _context.Users.AnyAsync(x => x.Id == userId, cancellationToken))
            return null;

        var roleIds = _context.UserRoles
            .Where(x => x.UserId == userId && !x.Role!.IsDeleted && x.Role.IsActive)
            .Select(x => x.RoleId);

        var isAdministrator = await roleIds.AnyAsync(id => id == ProtectedAccounts.AdministratorRoleId, cancellationToken);

        var grants = await _context.Privileges
            .Where(p => roleIds.Contains(p.RoleId) && !p.IsDeleted && p.IsActive
                && !p.Resource!.IsDeleted && p.Resource.IsActive && p.Resource.IsFeatureEnabled
                && !p.Resource.Module!.IsDeleted && p.Resource.Module.IsActive)
            .Select(p => new Grant(p.Resource!.Url, p.SecurityActionId, p.ScopeId))
            .ToListAsync(cancellationToken);

        return new UserAccess(userId, isAdministrator, grants);
    }

    public async Task<IReadOnlyList<ResourceEntry>> GetActiveResources(CancellationToken cancellationToken)
        => await _context.Resources
            .Where(r => !r.IsDeleted && r.IsActive && r.IsFeatureEnabled && !r.Module!.IsDeleted && r.Module.IsActive)
            .OrderBy(r => r.Module!.DisplayOrder).ThenBy(r => r.Module!.Name).ThenBy(r => r.DisplayOrder).ThenBy(r => r.Name)
            .Select(r => new ResourceEntry(r.Id, r.ParentId, r.Module!.Name, r.Name, r.Url, r.Icon, r.IsMenu, r.Module!.Icon))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<int>> GetSecurityActionIds(CancellationToken cancellationToken)
        => await _context.SecurityActions.Select(x => x.Id).OrderBy(x => x).ToListAsync(cancellationToken);

    // Inclui recursos desativados: reativá-los não pode surpreender quem concedeu o perfil.
    public async Task<IReadOnlyList<Grant>> GetRoleGrants(Guid roleId, CancellationToken cancellationToken)
        => await _context.Privileges
            .Where(p => p.RoleId == roleId && !p.IsDeleted)
            .Select(p => new Grant(p.Resource!.Url, p.SecurityActionId, p.ScopeId))
            .ToListAsync(cancellationToken);

    public Task<bool> IsSystemRole(Guid roleId, CancellationToken cancellationToken)
        => _context.Roles.AnyAsync(x => x.Id == roleId && x.IsSystem, cancellationToken);

    public Task<string?> GetResourceUrl(Guid resourceId, CancellationToken cancellationToken)
        => _context.Resources.Where(x => x.Id == resourceId && !x.IsDeleted).Select(x => (string?)x.Url).FirstOrDefaultAsync(cancellationToken);

    public Task<Guid?> GetTokenUserId(Guid tokenId, CancellationToken cancellationToken)
        => _context.UserTokens.Where(x => x.Id == tokenId).Select(x => (Guid?)x.UserId).FirstOrDefaultAsync(cancellationToken);

    public Task<bool> UnitInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => _context.VisibleUnits(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> TeamInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => _context.VisibleTeams(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> ModuleInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => _context.VisibleModules(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> ResourceInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => _context.VisibleResources(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> PrivilegeInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => _context.VisiblePrivileges(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> RoleInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => _context.VisibleRoles(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> UserInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => _context.VisibleUsers(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> TokenInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => _context.VisibleTokens(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> UserRoleInScope(ScopeFilter filter, UserRoleKey key, CancellationToken cancellationToken)
        => _context.VisibleUserRoles(filter).AnyAsync(x => x.UserId == key.UserId && x.RoleId == key.RoleId, cancellationToken);

    public Task<bool> UserTeamInScope(ScopeFilter filter, UserTeamKey key, CancellationToken cancellationToken)
        => _context.VisibleUserTeams(filter).AnyAsync(x => x.UserId == key.UserId && x.TeamId == key.TeamId, cancellationToken);

    public Task<bool> UserUnitInScope(ScopeFilter filter, UserUnitKey key, CancellationToken cancellationToken)
        => _context.VisibleUserUnits(filter).AnyAsync(x => x.UserId == key.UserId && x.UnitId == key.UnitId, cancellationToken);

    public Task<bool> UnitIsReachable(ScopeFilter filter, Guid unitId, CancellationToken cancellationToken)
        => _context.ReachableUnits(filter).AnyAsync(x => x.Id == unitId, cancellationToken);

    public Task<bool> TeamIsReachable(ScopeFilter filter, Guid teamId, CancellationToken cancellationToken)
        => _context.ReachableTeams(filter).AnyAsync(x => x.Id == teamId, cancellationToken);
}
