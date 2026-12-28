using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Interfaces.Repositories.Users;
using CoffeeBreak.Domain.Model.DTO.Users.UserTokensDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace CoffeeBreak.Persistence.Repositories.Users;

public class UserTokenRepository : IUserTokensRepository
{
    private readonly AppDbContext _context;
    public UserTokenRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Create(UserTokenRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            throw new BusinessException("O token é obrigatório.");

        await EnsureUser(request.UserId, cancellationToken);

        var entity = new UserToken { Id = Guid.NewGuid(), CreatedAt = DateTime.UtcNow };
        Apply(entity, request);

        _context.UserTokens.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, UserTokenRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        await EnsureUser(request.UserId, cancellationToken);
        Apply(entity, request);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Token não é apagado: a exclusão é a revogação.</summary>
    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.RevokedAt ??= DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<UserTokenShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.VisibleTokens(query.RequireScope()).AsNoTracking();
        if (query.Term is { } term)
            items = items.Where(x => (x.User!.FirstName + " " + x.User!.LastName).Contains(term));

        return await items
            .OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => new UserTokenShort
            {
                Id = x.Id,
                UserId = x.UserId!.Value,
                UserName = x.User!.FirstName + " " + x.User!.LastName,
                Type = x.Type,
                CreatedAt = x.CreatedAt,
                ExpiresAt = x.ExpiresAt,
                RevokedAt = x.RevokedAt
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<UserTokenResponse?> GetById(Guid Id, CancellationToken cancellationToken)
    {
        return await _context.UserTokens
            .AsNoTracking()
            .Where(x => x.Id == Id && x.UserId != null)
            .Select(x => new UserTokenResponse
            {
                Id = x.Id,
                UserId = x.UserId!.Value,
                UserName = x.User!.FirstName + " " + x.User!.LastName,
                Type = x.Type,
                CreatedAt = x.CreatedAt,
                ExpiresAt = x.ExpiresAt,
                RevokedAt = x.RevokedAt,
                FailedAttempts = x.FailedAttempts,
                CreatedByIp = x.CreatedByIp
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task EnsureUser(Guid userId, CancellationToken cancellationToken)
    {
        await _context.Users.Require(x => x.Id == userId && !x.IsDeleted,
            "Usuário inexistente.", cancellationToken);
    }

    private async Task<UserToken> Find(Guid Id, CancellationToken cancellationToken)
        => await _context.UserTokens.FirstOrDefaultAsync(x => x.Id == Id, cancellationToken)
            ?? throw new NotFoundException("UserToken not found");

    private static void Apply(UserToken entity, UserTokenRequest request)
    {
        entity.UserId = request.UserId;
        entity.Type = request.Type;
        entity.ExpiresAt = request.ExpiresAt;
        entity.CreatedByIp = request.CreatedByIp;

        // Somente o HASH (SHA-256) é persistido.
        if (!string.IsNullOrWhiteSpace(request.Token))
            entity.TokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));
    }
}
