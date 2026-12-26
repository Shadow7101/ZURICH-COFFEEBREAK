using CoffeeBreak.Domain.Model.DTO.Security.Access;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Users.UserRolesDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UserTeamsDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UserUnitsDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Security;

/// <summary>Consultas da autorização. "...InScope" verifica, no banco, se o registro está no alcance informado.</summary>
public interface IAccessRepository
{
    /// <summary>Nulo quando o usuário não existe, está excluído ou inativo.</summary>
    Task<UserAccess?> GetAccess(Guid userId, CancellationToken cancellationToken);

    /// <summary>Direitos de um usuário, ativo ou não (para saber quem pode administrá-lo).</summary>
    Task<UserAccess?> GetTargetAccess(Guid userId, CancellationToken cancellationToken);

    /// <summary>Recursos ativos de módulos ativos, ordenados por módulo e posição.</summary>
    Task<IReadOnlyList<ResourceEntry>> GetActiveResources(CancellationToken cancellationToken);
    Task<IReadOnlyList<int>> GetSecurityActionIds(CancellationToken cancellationToken);

    Task<IReadOnlyList<Grant>> GetRoleGrants(Guid roleId, CancellationToken cancellationToken);
    Task<bool> IsSystemRole(Guid roleId, CancellationToken cancellationToken);
    Task<string?> GetResourceUrl(Guid resourceId, CancellationToken cancellationToken);
    Task<Guid?> GetTokenUserId(Guid tokenId, CancellationToken cancellationToken);

    Task<bool> UnitInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    Task<bool> TeamInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    Task<bool> ModuleInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    Task<bool> ResourceInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    Task<bool> PrivilegeInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    Task<bool> RoleInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    Task<bool> UserInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    Task<bool> TokenInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    Task<bool> UserRoleInScope(ScopeFilter filter, UserRoleKey key, CancellationToken cancellationToken);
    Task<bool> UserTeamInScope(ScopeFilter filter, UserTeamKey key, CancellationToken cancellationToken);
    Task<bool> UserUnitInScope(ScopeFilter filter, UserUnitKey key, CancellationToken cancellationToken);

    /// <summary>Unidades e equipes em que o usuário pode colocar registros (vínculo real, não autoria).</summary>
    Task<bool> UnitIsReachable(ScopeFilter filter, Guid unitId, CancellationToken cancellationToken);
    Task<bool> TeamIsReachable(ScopeFilter filter, Guid teamId, CancellationToken cancellationToken);
}
