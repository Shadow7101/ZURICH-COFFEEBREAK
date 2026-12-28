using CoffeeBreak.Domain.Model.Entities.Menu;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Model.DTO.Security.PrivilegesDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Security;

public class PrivilegeRepository : IPrivilegesRepository
{
    private readonly AppDbContext _context;
    public PrivilegeRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Create(PrivilegeRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await Validate(null, request, cancellationToken);

        var entity = new Privilege
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            CreatedById = createdById
        };
        Apply(entity, request);

        _context.Privileges.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, PrivilegeRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.EnsureVersion(request.Version);
        await Validate(Id, request, cancellationToken);

        Apply(entity, request);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);

        _context.Privileges.Remove(entity);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<PrivilegeShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.VisiblePrivileges(query.RequireScope()).AsNoTracking();
        if (query.Term is { } term)
            items = items.Where(x => x.Role!.Name.Contains(term) || x.Resource!.Name.Contains(term));

        return await items
            .OrderBy(x => x.Role!.Name).ThenBy(x => x.Resource!.Name)
            .ThenBy(x => x.SecurityActionId).ThenBy(x => x.Id)
            .Select(x => new PrivilegeShort
            {
                Id = x.Id,
                RoleId = x.RoleId,
                SecurityActionId = x.SecurityActionId,
                ScopeId = x.ScopeId,
                RoleName = x.Role!.Name,
                ResourceName = x.Resource!.Name,
                SecurityActionName = x.SecurityAction!.Name,
                ScopeName = x.Scope!.Name,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<PrivilegeResponse?> GetById(Guid Id, CancellationToken cancellationToken)
    {
        return await _context.Privileges
            .AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new PrivilegeResponse
            {
                Id = x.Id,
                Version = x.RowVersion,
                RoleId = x.RoleId,
                ResourceId = x.ResourceId,
                SecurityActionId = x.SecurityActionId,
                ScopeId = x.ScopeId,
                RoleName = x.Role!.Name,
                ResourceName = x.Resource!.Name,
                SecurityActionName = x.SecurityAction!.Name,
                ScopeName = x.Scope!.Name,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Privilege> Find(Guid Id, CancellationToken cancellationToken)
        => await _context.Privileges.FirstOrDefaultAsync(x => x.Id == Id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Privilege not found");

    private static void Apply(Privilege entity, PrivilegeRequest request)
    {
        entity.RoleId = request.RoleId;
        entity.ResourceId = request.ResourceId;
        entity.SecurityActionId = request.SecurityActionId;
        entity.ScopeId = request.ScopeId;
    }

    private async Task Validate(Guid? Id, PrivilegeRequest request, CancellationToken cancellationToken)
    {
        await _context.Roles.Require(x => x.Id == request.RoleId && !x.IsDeleted,
            "Perfil inexistente.", cancellationToken);
                await _context.Resources.Require(x => x.Id == request.ResourceId && !x.IsDeleted,
            "Recurso inexistente.", cancellationToken);
        await _context.SecurityActions.Require(x => x.Id == request.SecurityActionId, "Ação inexistente.", cancellationToken);
        await _context.Scopes.Require(x => x.Id == request.ScopeId, "Escopo inexistente.", cancellationToken);
        await _context.Privileges.Forbid(x => x.Id != Id && x.RoleId == request.RoleId && x.ResourceId == request.ResourceId
                && x.SecurityActionId == request.SecurityActionId && !x.IsDeleted,
            "Já existe um privilégio para este perfil, recurso e ação.", cancellationToken);
    }
}
