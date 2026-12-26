using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Security.Access;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Security.Authorization;

/// <summary>Resultado de uma verificação: quem é o usuário e até onde vai o privilégio usado.</summary>
public record Permission(UserAccess Access, int Scope)
{
    public bool IsAdministrator => Access.IsAdministrator;

    /// <summary>
    /// Para o Administrador, um registro fora do alcance não existe (404); para os demais, o acesso é negado.
    /// </summary>
    public void EnsureReachable(bool inScope)
    {
        if (inScope)
            return;
        if (IsAdministrator)
            throw new NotFoundException("Registro não encontrado.");
        Authorizer.Ensure(false);
    }

    /// <summary>Filtro que a consulta aplica no banco.</summary>
    public ScopeFilter ToFilter() => new(Access.UserId, Scope);
}

/// <summary>Regras comuns aos decorators de autorização. Negado é o padrão; nada é guardado em cache.</summary>
public class Authorizer
{
    public IAccessRepository Repository { get; }

    public Authorizer(IAccessRepository repository)
    {
        Repository = repository;
    }

    public async Task<Permission> Require(Guid userId, string resourceUrl, int securityActionId, CancellationToken cancellationToken, int minimumScope = ScopeIds.Own)
    {
        var access = await Repository.GetAccess(userId, cancellationToken);
        var scope = access?.ScopeFor(resourceUrl, securityActionId) ?? ScopeIds.None;
        if (access == null || scope < minimumScope)
            throw Denied();
        return new Permission(access, scope);
    }

    public static void Ensure(bool allowed)
    {
        if (!allowed)
            throw Denied();
    }

    /// <summary>
    /// Para mexer em uma conta (dados, senha, perfis, tokens) é preciso alcançá-la e ela não pode ter mais direitos
    /// que os do próprio usuário: do contrário bastaria tomar a conta para ganhar esses direitos.
    /// </summary>
    public async Task EnsureCanManageUser(Permission permission, Guid targetUserId, CancellationToken cancellationToken)
    {
        if (permission.IsAdministrator || targetUserId == permission.Access.UserId)
            return;

        Ensure(await Repository.UserInScope(permission.ToFilter(), targetUserId, cancellationToken));

        var target = await Repository.GetTargetAccess(targetUserId, cancellationToken);
        Ensure(target != null && !target.IsAdministrator && permission.Access.Covers(target.Grants));
    }

    /// <summary>Só se entrega, retira ou altera um perfil cujos direitos o usuário também tem.</summary>
    public async Task EnsureCanManageRole(Permission permission, Guid roleId, CancellationToken cancellationToken)
    {
        if (permission.IsAdministrator)
            return;

        Ensure(roleId != ProtectedAccounts.AdministratorRoleId);
        Ensure(await Repository.RoleInScope(permission.ToFilter() with { Scope = ScopeIds.Tenant }, roleId, cancellationToken));
        Ensure(permission.Access.Covers(await Repository.GetRoleGrants(roleId, cancellationToken)));
    }

    private static ForbiddenException Denied() => new("Você não tem permissão para esta operação.");
}
