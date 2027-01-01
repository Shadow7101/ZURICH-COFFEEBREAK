using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Model.Entities.Security;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Security;

public class AuthRepository : IAuthRepository
{
    private readonly AppDbContext _context;
    public AuthRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<User?> FindByEmail(string email, CancellationToken cancellationToken)
        => _context.Users.FirstOrDefaultAsync(x => x.Email == email && !x.IsDeleted, cancellationToken);

    public Task<User?> FindById(Guid userId, CancellationToken cancellationToken)
        => _context.Users.FirstOrDefaultAsync(x => x.Id == userId && !x.IsDeleted, cancellationToken);

    public Task<UserToken?> FindSession(string tokenHash, CancellationToken cancellationToken)
        => _context.UserTokens.AsNoTracking().Include(x => x.User)
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash && x.Type == UserTokenType.Session, cancellationToken);

    public Task<UserToken?> FindLatestPasswordReset(Guid userId, CancellationToken cancellationToken)
        => _context.UserTokens.AsNoTracking()
            .Where(x => x.UserId == userId && x.Type == UserTokenType.PasswordReset)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountPasswordResets(Guid userId, DateTime since, CancellationToken cancellationToken)
        => _context.UserTokens
            .CountAsync(x => x.UserId == userId && x.Type == UserTokenType.PasswordReset && x.CreatedAt > since, cancellationToken);

    public void Add(UserToken token) => _context.UserTokens.Add(token);

    public async Task<bool> TryRevoke(Guid tokenId, DateTime utcNow, CancellationToken cancellationToken)
        => await _context.UserTokens.Where(x => x.Id == tokenId && x.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, utcNow), cancellationToken) == 1;

    public Task RevokeAll(Guid userId, UserTokenType type, DateTime utcNow, CancellationToken cancellationToken)
        => _context.UserTokens.Where(x => x.UserId == userId && x.Type == type && x.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, utcNow), cancellationToken);

    public async Task RegisterFailedLogin(Guid userId, int maxAttempts, DateTime lockoutEnd, CancellationToken cancellationToken)
    {
        await _context.Users.Where(x => x.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.FailedLoginAttempts, x => x.FailedLoginAttempts + 1), cancellationToken);
        await _context.Users.Where(x => x.Id == userId && x.FailedLoginAttempts >= maxAttempts)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.LockoutEnd, lockoutEnd)
                .SetProperty(x => x.FailedLoginAttempts, 0), cancellationToken);
    }

    public async Task<bool> TryReserveResetAttempt(Guid tokenId, int maxAttempts, CancellationToken cancellationToken)
        => await _context.UserTokens.Where(x => x.Id == tokenId && x.RevokedAt == null && x.FailedAttempts < maxAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.FailedAttempts, x => x.FailedAttempts + 1), cancellationToken) == 1;

    public Task ReleaseResetAttempt(Guid tokenId, CancellationToken cancellationToken)
        => _context.UserTokens.Where(x => x.Id == tokenId && x.FailedAttempts > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.FailedAttempts, x => x.FailedAttempts - 1), cancellationToken);

    public Task RevokeExhaustedReset(Guid tokenId, int maxAttempts, DateTime utcNow, CancellationToken cancellationToken)
        => _context.UserTokens.Where(x => x.Id == tokenId && x.RevokedAt == null && x.FailedAttempts >= maxAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, utcNow), cancellationToken);

    public Task Touch(Guid tokenId, DateTime utcNow, CancellationToken cancellationToken)
        => _context.UserTokens.Where(x => x.Id == tokenId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastUsedAt, utcNow), cancellationToken);

    public Task DeleteDeadAnonymousSessions(DateTime utcNow, CancellationToken cancellationToken)
        => _context.UserTokens
            .Where(x => x.Type == UserTokenType.Session && x.UserId == null && (x.RevokedAt != null || x.ExpiresAt <= utcNow))
            .ExecuteDeleteAsync(cancellationToken);

    public Task SaveChanges(CancellationToken cancellationToken) => _context.SaveChangesAsync(cancellationToken);
}
