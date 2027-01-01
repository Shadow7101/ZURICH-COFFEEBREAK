using CoffeeBreak.Domain.Interfaces.Repositories.Users;
using CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;
using CoffeeBreak.Persistence.Security;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Persistence.Auditing;

namespace CoffeeBreak.Persistence.Repositories.Users;

public class UserRepository : IUsersRepository
{
    private readonly AppDbContext _context;
    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Create(UserRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Password))
            throw new BusinessException("A senha é obrigatória.");
        await EnsureEmailAvailable(request.Email, cancellationToken);

        var entity = new User
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            CreatedById = createdById
        };
        entity.Email = request.Email;
        Apply(entity, request);
        _context.Users.Add(entity);
        await SetAdministrator(entity.Id, request.IsAdmin, createdById, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, UserRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.EnsureVersion(request.Version);
        if (ProtectedAccounts.IsProtectedUser(Id) && (updatedById != Id || !request.IsAdmin))
            throw new BusinessException("O usuário Admin só pode ser alterado por ele mesmo e não perde o perfil.");
        // Só a caixa das letras pode vir diferente, e o gravado fica como está.
        if (!string.Equals(entity.Email, request.Email, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("O e-mail não pode ser alterado.");

        if (request.IsAdmin)
            await _context.Approvers.Forbid(x => x.UserId == Id, "Usuário de fornecedor não pode ser administrador.", cancellationToken);

        Apply(entity, request);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;
        await SetAdministrator(Id, request.IsAdmin, updatedById, cancellationToken);

        // Senha nova encerra as sessões: sem isso quem abriu uma sessão antes continuaria dentro.
        if (!string.IsNullOrWhiteSpace(request.Password))
            await RevokeTokens(Id, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        if (ProtectedAccounts.IsProtectedUser(Id))
            throw new BusinessException("O usuário Admin não pode ser excluído.");

        var entity = await Find(Id, cancellationToken);
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;

        // Vínculos e sessões não sobrevivem à conta.
        _context.UserRoles.RemoveRange(await _context.UserRoles.Where(x => x.UserId == Id).ToListAsync(cancellationToken));
        _context.Approvers.RemoveRange(await _context.Approvers.Where(x => x.UserId == Id).ToListAsync(cancellationToken));
        _context.UserTeams.RemoveRange(await _context.UserTeams.Where(x => x.UserId == Id).ToListAsync(cancellationToken));
        _context.UserUnits.RemoveRange(await _context.UserUnits.Where(x => x.UserId == Id).ToListAsync(cancellationToken));
        await RevokeTokens(Id, cancellationToken);

        // Uma conta excluída deixa de ser responsável por unidades.
        foreach (var unit in await _context.Units.Where(x => x.ManagerId == Id).ToListAsync(cancellationToken))
        {
            unit.ManagerId = null;
            unit.UpdatedAt = entity.DeletedAt;
            unit.UpdatedById = deletedById;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task SetActive(Guid Id, bool active, Guid updatedById, CancellationToken cancellationToken)
    {
        if (!active && ProtectedAccounts.IsProtectedUser(Id))
            throw new BusinessException("O usuário Admin não pode ser bloqueado.");

        var entity = await Find(Id, cancellationToken);
        entity.IsActive = active;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;

        if (active)
        {
            entity.FailedLoginAttempts = 0;
            entity.LockoutEnd = null;
        }
        else
        {
            // As sessões antigas não voltam a valer depois do desbloqueio.
            entity.SecurityStamp = Guid.NewGuid();
            await RevokeTokens(Id, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<UserShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.VisibleUsers(query.RequireScope()).AsNoTracking();
        if (query.Term is { } term)
            items = items.Where(x => (x.FirstName + " " + x.LastName).Contains(term) || x.Email.Contains(term) || x.Position.Contains(term));

        return await items
            .OrderBy(x => x.FirstName).ThenBy(x => x.LastName).ThenBy(x => x.Id)
            .Select(x => new UserShort
            {
                Id = x.Id,
                Name = x.FirstName + " " + x.LastName,
                Email = x.Email,
                Position = x.Position,
                IsAdmin = _context.UserRoles.Any(r => r.UserId == x.Id && r.RoleId == ProtectedAccounts.AdministratorRoleId),
                IsActive = x.IsActive,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<UserResponse?> GetById(Guid Id, CancellationToken cancellationToken)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new UserResponse
            {
                Id = x.Id,
                Version = x.RowVersion,
                FirstName = x.FirstName,
                LastName = x.LastName,
                Email = x.Email,
                Position = x.Position,
                MobilePhone = x.MobilePhone,
                BirthDate = x.BirthDate,
                Cpf = x.Cpf,
                MustChangePassword = x.MustChangePassword,
                IsAdmin = _context.UserRoles.Any(r => r.UserId == x.Id && r.RoleId == ProtectedAccounts.AdministratorRoleId),
                IsActive = x.IsActive,
                LastLoginAt = x.LastLoginAt,
                Roles = _context.UserRoles.Where(r => r.UserId == x.Id).Select(r => new ItemDTO { Id = r.RoleId, Name = r.Role!.Name }).ToList(),
                Units = _context.UserUnits.Where(u => u.UserId == x.Id).Select(u => new ItemDTO { Id = u.UnitId, Name = u.Unit!.Name }).ToList(),
                Teams = _context.UserTeams.Where(t => t.UserId == x.Id).Select(t => new ItemDTO { Id = t.TeamId, Name = t.Team!.Name }).ToList(),
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<IReadOnlyList<ChangeHistoryItem>> History(Guid Id, CancellationToken cancellationToken)
        => _context.UserHistory.Of(Id, cancellationToken);

    /// <summary>Revoga sessões e códigos de recuperação pendentes. Quem chama grava.</summary>
    private async Task RevokeTokens(Guid userId, CancellationToken cancellationToken)
    {
        foreach (var token in await _context.UserTokens.Where(x => x.UserId == userId && x.RevokedAt == null).ToListAsync(cancellationToken))
            token.RevokedAt = DateTime.UtcNow;
    }

    private async Task<User> Find(Guid Id, CancellationToken cancellationToken)
        => await _context.Users.FirstOrDefaultAsync(x => x.Id == Id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("User not found");

    private async Task EnsureEmailAvailable(string email, CancellationToken cancellationToken)
    {
        if (await _context.Users.AnyAsync(x => x.Email == email && !x.IsDeleted, cancellationToken))
            throw new BusinessException("E-mail já cadastrado.");
    }

    private async Task SetAdministrator(Guid userId, bool isAdmin, Guid currentUserId, CancellationToken cancellationToken)
    {
        var link = await _context.UserRoles.FirstOrDefaultAsync(
            x => x.UserId == userId && x.RoleId == ProtectedAccounts.AdministratorRoleId, cancellationToken);

        if (isAdmin && link == null)
            _context.UserRoles.Add(new UserRole
            {
                UserId = userId,
                RoleId = ProtectedAccounts.AdministratorRoleId,
                CreatedAt = DateTime.UtcNow,
                CreatedById = currentUserId
            });
        else if (!isAdmin && link != null)
            _context.UserRoles.Remove(link);
    }

    private static void Apply(User entity, UserRequest request)
    {
        entity.FirstName = request.FirstName;
        entity.LastName = request.LastName;
        entity.Position = request.Position;
        entity.MobilePhone = string.IsNullOrWhiteSpace(request.MobilePhone) ? null : request.MobilePhone.Trim();
        entity.BirthDate = request.BirthDate;
        entity.Cpf = PersonRules.Digits(request.Cpf);
        entity.MustChangePassword = request.MustChangePassword;

        // Senha em branco na alteração mantém a atual.
        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            entity.PasswordHash = PasswordHasher.Hash(request.Password);
            entity.SecurityStamp = Guid.NewGuid();
        }
    }
}
