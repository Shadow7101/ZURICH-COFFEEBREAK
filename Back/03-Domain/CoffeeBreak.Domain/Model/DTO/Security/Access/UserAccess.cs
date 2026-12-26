using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Domain.Model.DTO.Security.Access;

/// <summary>Privilégio concedido: recurso (Url), ação e abrangência.</summary>
public record Grant(string ResourceUrl, int SecurityActionId, int ScopeId);

/// <summary>Direitos efetivos de um usuário (soma dos perfis).</summary>
public record UserAccess(Guid UserId, bool IsAdministrator, IReadOnlyList<Grant> Grants)
{
    public int ScopeFor(string resourceUrl, int securityActionId)
    {
        if (IsAdministrator)
            return ScopeIds.Tenant; // sempre concedido, sem consultar privilégios

        return Grants
            .Where(g => g.SecurityActionId == securityActionId && g.ScopeId is >= ScopeIds.Own and <= ScopeIds.Tenant
                && string.Equals(g.ResourceUrl, resourceUrl, StringComparison.OrdinalIgnoreCase))
            .Select(g => g.ScopeId)
            .DefaultIfEmpty(ScopeIds.None)
            .Max();
    }

    /// <summary>Verdadeiro quando todos os privilégios informados cabem nos deste usuário.</summary>
    public bool Covers(IEnumerable<Grant> grants)
        => IsAdministrator || grants.All(g => g.ScopeId <= ScopeFor(g.ResourceUrl, g.SecurityActionId));
}
