using CoffeeBreak.Domain.Interfaces.Repositories.Users;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Users.RoleTagsDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Users;

public class RoleTagsRepository(AppDbContext context) : IRoleTagsRepository
{
    public async Task<Guid> Create(RoleTagRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await EnsureName(null, request, cancellationToken);
        var entity = new RoleTags { Id = Guid.NewGuid(), CreatedAt = DateTime.UtcNow, CreatedById = createdById };
        Apply(entity, request);
        context.RoleTags.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, RoleTagRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.EnsureVersion(request.Version);
        await EnsureName(Id, request, cancellationToken);
        Apply(entity, request);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        // A tag fica (exclusão lógica); os vínculos com os perfis deixam de existir.
        context.RoleRoleTags.RemoveRange(await context.RoleRoleTags.Where(x => x.RoleTagId == Id).ToListAsync(cancellationToken));
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<RoleTagShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        query.RequireScope();
        var items = context.RoleTags.AsNoTracking().Where(x => !x.IsDeleted);
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term));

        return await items
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new RoleTagShort { Id = x.Id, Name = x.Name, Color = x.Color })
            .ToPage(query, cancellationToken);
    }

    public async Task<RoleTagResponse?> GetById(Guid Id, CancellationToken cancellationToken)
        => await context.RoleTags.AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new RoleTagResponse { Id = x.Id, Name = x.Name, Color = x.Color, Version = x.RowVersion })
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<RoleTags> Find(Guid id, CancellationToken cancellationToken)
        => await context.RoleTags.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Chip não encontrado.");

    private Task EnsureName(Guid? id, RoleTagRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        return context.RoleTags.Forbid(x => x.Id != id && x.Name == name && !x.IsDeleted,
            "Já existe um chip com este nome.", cancellationToken);
    }

    private static void Apply(RoleTags entity, RoleTagRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Color = request.Color;
    }
}
