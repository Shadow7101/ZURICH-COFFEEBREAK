using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Security;

/// <summary>Acesso a dados da autenticação. Usuários excluídos nunca são devolvidos.</summary>
public interface IAuthRepository
{
    Task<User?> FindByEmail(string email, CancellationToken cancellationToken);
    Task<User?> FindById(Guid userId, CancellationToken cancellationToken);
    Task<UserToken?> FindSession(string tokenHash, CancellationToken cancellationToken);
    Task<UserToken?> FindActivePasswordReset(Guid userId, DateTime utcNow, CancellationToken cancellationToken);

    void Add(UserToken token);

    /// <summary>Revoga somente se ainda não revogado; falso quando outra requisição chegou antes.</summary>
    Task<bool> TryRevoke(Guid tokenId, DateTime utcNow, CancellationToken cancellationToken);
    Task RevokeAll(Guid userId, UserTokenType type, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Incrementos atômicos: tentativas simultâneas não podem escapar da contagem.</summary>
    Task RegisterFailedLogin(Guid userId, int maxAttempts, DateTime lockoutEnd, CancellationToken cancellationToken);
    Task RegisterFailedReset(Guid tokenId, int maxAttempts, DateTime utcNow, CancellationToken cancellationToken);

    Task SaveChanges(CancellationToken cancellationToken);
    Task Touch(Guid tokenId, DateTime utcNow, CancellationToken cancellationToken);
    Task DeleteDeadAnonymousSessions(DateTime utcNow, CancellationToken cancellationToken);
}
