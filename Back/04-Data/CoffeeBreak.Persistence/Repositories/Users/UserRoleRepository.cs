using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Interfaces.Repositories.Users;
using CoffeeBreak.Domain.Model.DTO.Users.UserRolesDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Users;

public class UserRoleRepository : IUserRolesRepository
{
    private readonly AppDbContext _context;
    public UserRoleRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<UserRoleKey> Create(UserRoleRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        var id = new UserRoleKey(request.UserId, request.RoleId);
        await EnsureReferences(id, cancellationToken);
        await EnsureNotDuplicated(id, cancellationToken);

        _context.UserRoles.Add(NewEntity(id, createdById));
        await _context.SaveChangesAsync(cancellationToken);
        return id;
    }

    /// <summary>Como todos os campos fazem parte da chave, alterar significa trocar a associação.</summary>
    public async Task Update(UserRoleKey Id, UserRoleRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        var newId = new UserRoleKey(request.UserId, request.RoleId);
        if (newId == Id)
            return;

        EnsureNotProtected(Id);
        await EnsureReferences(newId, cancellationToken);
        await EnsureNotDuplicated(newId, cancellationToken);
        _context.UserRoles.Remove(entity);
        _context.UserRoles.Add(NewEntity(newId, updatedById));
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(UserRoleKey Id, Guid deletedById, CancellationToken cancellationToken)
    {
        EnsureNotProtected(Id);
        var entity = await Find(Id, cancellationToken);
        _context.UserRoles.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<UserRoleShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.VisibleUserRoles(query.RequireScope()).AsNoTracking();
        if (query.LinkedId is { } roleId)
            items = items.Where(x => x.RoleId == roleId);
        if (query.Term is { } term)
            items = items.Where(x => (x.User!.FirstName + " " + x.User!.LastName).Contains(term) || x.Role!.Name.Contains(term));

        return await items
            .OrderBy(x => x.User!.FirstName).ThenBy(x => x.UserId).ThenBy(x => x.RoleId)
            .Select(x => new UserRoleShort
            {
                UserId = x.UserId,
                UserName = x.User!.FirstName + " " + x.User!.LastName,
                RoleId = x.RoleId,
                RoleName = x.Role!.Name,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<UserRoleResponse?> GetById(UserRoleKey Id, CancellationToken cancellationToken)
    {
        return await _context.UserRoles
            .AsNoTracking()
            .Where(x => x.UserId == Id.UserId && x.RoleId == Id.RoleId)
            .Select(x => new UserRoleResponse
            {
                UserId = x.UserId,
                UserName = x.User!.FirstName + " " + x.User!.LastName,
                RoleId = x.RoleId,
                RoleName = x.Role!.Name,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<UserRole> Find(UserRoleKey Id, CancellationToken cancellationToken)
        => await _context.UserRoles.FirstOrDefaultAsync(x => x.UserId == Id.UserId && x.RoleId == Id.RoleId, cancellationToken)
            ?? throw new NotFoundException("UserRole not found");

    private async Task EnsureReferences(UserRoleKey Id, CancellationToken cancellationToken)
    {
        await _context.Users.Require(x => x.Id == Id.UserId && !x.IsDeleted,
            "Usuário inexistente.", cancellationToken);
        if (Id.RoleId == ProtectedAccounts.AdministratorRoleId || Id.RoleId == ProtectedAccounts.UserRoleId)
            await _context.Approvers.Forbid(x => x.UserId == Id.UserId,
                "Usuário de fornecedor não pode ter perfil interno.", cancellationToken);
        await _context.Roles.Require(x => x.Id == Id.RoleId && !x.IsDeleted,
            "Perfil inexistente.", cancellationToken);
    }

    private async Task EnsureNotDuplicated(UserRoleKey Id, CancellationToken cancellationToken)
    {
        if (await _context.UserRoles.AnyAsync(x => x.UserId == Id.UserId && x.RoleId == Id.RoleId, cancellationToken))
            throw new BusinessException("Associação já cadastrada.");
    }

    private static UserRole NewEntity(UserRoleKey Id, Guid createdById) => new()
    {
        UserId = Id.UserId,
        RoleId = Id.RoleId,
        CreatedAt = DateTime.UtcNow,
        CreatedById = createdById
    };

    private static void EnsureNotProtected(UserRoleKey Id)
    {
        if (ProtectedAccounts.IsProtectedUser(Id.UserId) && Id.RoleId == ProtectedAccounts.AdministratorRoleId)
            throw new BusinessException("O perfil do usuário Admin não pode ser removido.");
    }
}
