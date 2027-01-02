using CoffeeBreak.Domain.Interfaces.Repositories.Users;
using CoffeeBreak.Domain.Model.DTO.Users.RoleTagsDTO;
using CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;
using CoffeeBreak.Domain.Model.DTO.Common;

namespace CoffeeBreak.Persistence.Repositories.Users;

public class RoleRepository : IRolesRepository
{
    private readonly AppDbContext _context;
    public RoleRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Create(RoleRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await Validate(null, request, cancellationToken);

        var entity = new Role
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            CreatedById = createdById
        };
        Apply(entity, request);
        await SetTags(entity, request.RoleTagIds, cancellationToken);

        _context.Roles.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, RoleRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.EnsureVersion(request.Version);
        await Validate(Id, request, cancellationToken);
        if (request.IsActive == false && (Id == ProtectedAccounts.AdministratorRoleId || entity.IsSystem))
            throw new BusinessException("Perfil de sistema não pode ser desabilitado.");

        Apply(entity, request);
        await SetTags(entity, request.RoleTagIds, cancellationToken);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        EnsureNotAdministrator(Id);
        if (Id == ProtectedAccounts.FacilitiesRoleId || Id == ProtectedAccounts.ReceivingRoleId)
            throw new BusinessException("Este perfil é usado pelas regras do Coffee Break e não pode ser excluído.");

        await _context.UserRoles.Forbid(x => x.RoleId == Id && !x.User!.IsDeleted,
            "O perfil está atribuído a usuários.", cancellationToken);
        // Os privilégios só existem em função do perfil.
        _context.Privileges.RemoveRange(await _context.Privileges.Where(x => x.RoleId == Id).ToListAsync(cancellationToken));

        _context.RoleRoleTags.RemoveRange(await _context.RoleRoleTags.Where(x => x.RoleId == Id).ToListAsync(cancellationToken));

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<RoleShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.VisibleRoles(query.RequireScope()).AsNoTracking();
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term) || x.Description!.Contains(term));

        if (query.RoleTagIds is { Count: > 0 } tagIds)
            items = items.Where(x => x.RoleTags.Any(t => tagIds.Contains(t.RoleTagId)));

        return await items
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new RoleShort
            {
                Id = x.Id, IsActive = x.IsActive, IsSystem = x.IsSystem,
                Name = x.Name,
                Description = x.Description!,
                Tags = x.RoleTags.Where(t => !t.RoleTags!.IsDeleted).OrderBy(t => t.RoleTags!.Name)
                    .Select(t => new RoleTagShort { Id = t.RoleTagId, Name = t.RoleTags!.Name, Color = t.RoleTags!.Color }).ToList(),
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<RoleResponse?> GetById(Guid Id, CancellationToken cancellationToken)
    {
        return await _context.Roles
            .AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new RoleResponse
            {
                Id = x.Id, IsActive = x.IsActive,
                Version = x.RowVersion,
                Name = x.Name,
                Description = x.Description,
                IsSystem = x.IsSystem,
                Tags = x.RoleTags.Where(t => !t.RoleTags!.IsDeleted).OrderBy(t => t.RoleTags!.Name)
                    .Select(t => new RoleTagShort { Id = t.RoleTagId, Name = t.RoleTags!.Name, Color = t.RoleTags!.Color }).ToList(),
                Privileges = x.Privileges.Where(p => !p.IsDeleted).Select(p => new RolePrivilegeDTO
                {
                    Id = p.Id,
                    ResourceId = p.ResourceId,
                    SecurityActionId = p.SecurityActionId,
                    ScopeId = p.ScopeId,
                    Version = p.RowVersion
                }).ToList(),
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Role> Find(Guid Id, CancellationToken cancellationToken)
        => await _context.Roles.FirstOrDefaultAsync(x => x.Id == Id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Role not found");

    private static void Apply(Role entity, RoleRequest request)
    {
        entity.IsActive = request.IsActive ?? entity.IsActive;
        entity.Name = request.Name.Trim();
        entity.Description = request.Description ?? string.Empty; // coluna NOT NULL
        entity.IsSystem = request.IsSystem;
    }

    /// <summary>Deixa o perfil exatamente com as tags informadas; nulo mantém as atuais.</summary>
    private async Task SetTags(Role role, List<Guid>? tagIds, CancellationToken cancellationToken)
    {
        if (tagIds == null)
            return;

        var wanted = tagIds.Distinct().ToList();
        if (await _context.RoleTags.CountAsync(x => wanted.Contains(x.Id) && !x.IsDeleted, cancellationToken) != wanted.Count)
            throw new BusinessException("Chip não encontrado.");

        var current = await _context.RoleRoleTags.Where(x => x.RoleId == role.Id).ToListAsync(cancellationToken);
        _context.RoleRoleTags.RemoveRange(current.Where(x => !wanted.Contains(x.RoleTagId)));
        _context.RoleRoleTags.AddRange(wanted.Where(id => current.All(x => x.RoleTagId != id))
            .Select(id => new RoleRoleTags { RoleId = role.Id, RoleTagId = id }));
    }

    private static void EnsureNotAdministrator(Guid Id)
    {
        if (Id == ProtectedAccounts.AdministratorRoleId)
            throw new BusinessException("O perfil Administrador não pode ser alterado ou excluído.");
    }

    private async Task Validate(Guid? Id, RoleRequest request, CancellationToken cancellationToken)
    {
        if (Id != null)
            EnsureNotAdministrator(Id.Value);

        var name = request.Name.Trim();
        if (string.Equals(name, ProtectedAccounts.AdministratorRoleName, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("Nome de perfil reservado.");
        await _context.Roles.Forbid(x => x.Id != Id && x.Name == name && !x.IsDeleted,
            "Já existe um perfil com este nome.", cancellationToken);
    }
}
