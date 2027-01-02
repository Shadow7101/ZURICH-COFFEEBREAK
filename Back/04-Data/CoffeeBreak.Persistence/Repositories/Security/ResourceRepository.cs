using CoffeeBreak.Domain.Model.Entities.Menu;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Model.DTO.Security.ResourcesDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Security;

public class ResourceRepository : IResourcesRepository
{
    private readonly AppDbContext _context;
    public ResourceRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Create(ResourceRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await Validate(null, request, cancellationToken);

        var entity = new Resource
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            CreatedById = createdById
        };
        Apply(entity, request);

        _context.Resources.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, ResourceRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.EnsureVersion(request.Version);
        await Validate(Id, request, cancellationToken);

        if (request.IsActive == false && (entity.Url == ResourceKeys.Resources || entity.Url == ResourceKeys.Modules))
            throw new BusinessException("Não é possível desabilitar os cadastros de módulos e recursos: não haveria como habilitar de volta.");
        Apply(entity, request);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        if (SystemCatalog.IsSystemResource(Id))
            throw new BusinessException("Recurso de sistema não pode ser excluído.");

        var entity = await Find(Id, cancellationToken);

        await _context.Resources.Forbid(x => x.ParentId == Id && !x.IsDeleted,
            "O recurso possui recursos filhos.", cancellationToken);
        await _context.Privileges.Forbid(x => x.ResourceId == Id && !x.IsDeleted,
            "Há privilégios para este recurso.", cancellationToken);

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<ResourceShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.VisibleResources(query.RequireScope()).AsNoTracking();
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term) || x.Url.Contains(term));
        if (query.LinkedId is { } moduleId)
            items = items.Where(x => x.ModuleId == moduleId);

        return await items
            .OrderBy(x => x.Module!.DisplayOrder).ThenBy(x => x.Module!.Name)
            .ThenBy(x => x.DisplayOrder).ThenBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new ResourceShort
            {
                Id = x.Id, IsActive = x.IsActive,
                Name = x.Name,
                Url = x.Url,
                ModuleId = x.ModuleId,
                ParentId = x.ParentId,
                Icon = x.Icon,
                ModuleName = x.Module!.Name,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<ResourceResponse?> GetById(Guid Id, CancellationToken cancellationToken)
    {
        return await _context.Resources
            .AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new ResourceResponse
            {
                Id = x.Id, IsActive = x.IsActive,
                Version = x.RowVersion,
                ModuleId = x.ModuleId,
                ModuleName = x.Module!.Name,
                ParentId = x.ParentId,
                ParentName = x.Parent == null ? null : x.Parent.Name,
                Name = x.Name,
                Url = x.Url,
                Icon = x.Icon,
                DisplayOrder = x.DisplayOrder,
                IsMenu = x.IsMenu,
                IsFeatureEnabled = x.IsFeatureEnabled,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Resource> Find(Guid Id, CancellationToken cancellationToken)
        => await _context.Resources.FirstOrDefaultAsync(x => x.Id == Id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Resource not found");

    private static void Apply(Resource entity, ResourceRequest request)
    {
        entity.IsActive = request.IsActive ?? entity.IsActive;
        entity.ModuleId = request.ModuleId;
        entity.ParentId = request.ParentId;
        entity.Name = request.Name.Trim();
        entity.Url = request.Url;
        entity.Icon = request.Icon;
        entity.DisplayOrder = request.DisplayOrder;
        entity.IsMenu = request.IsMenu;
        entity.IsFeatureEnabled = request.IsFeatureEnabled;
    }

    private async Task Validate(Guid? Id, ResourceRequest request, CancellationToken cancellationToken)
    {
        // A Url é a chave da autorização: única e imutável nos recursos de sistema.
        await _context.Resources.Forbid(x => x.Id != Id && x.Url == request.Url && !x.IsDeleted,
            "Já existe um recurso com esta Url.", cancellationToken);
        if (Id != null && CoffeeBreak.Domain.Model.Seed.Menus.Resources.Any(r => r.Id == Id && r.Url != request.Url))
            throw new BusinessException("A Url de um recurso de sistema não pode ser alterada.");

        await _context.Modules.Require(x => x.Id == request.ModuleId && !x.IsDeleted,
            "Módulo inexistente.", cancellationToken);

        // Sobe pelos ancestrais para impedir ciclos.
        var visited = new HashSet<Guid>();
        for (var parentId = request.ParentId; parentId != null;)
        {
            if (parentId == Id || !visited.Add(parentId.Value))
                throw new BusinessException("Um recurso não pode ser pai dele mesmo, nem indiretamente.");

            var current = parentId.Value;
            var parent = await _context.Resources
                .Where(x => x.Id == current && !x.IsDeleted)
                .Select(x => new { x.ParentId, x.ModuleId })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new BusinessException("Recurso pai inexistente.");
            if (parent.ModuleId != request.ModuleId)
                throw new BusinessException("O recurso pai deve ser do mesmo módulo.");
            parentId = parent.ParentId;
        }

        if (Id != null)
            await _context.Resources.Forbid(x => x.ParentId == Id && !x.IsDeleted && x.ModuleId != request.ModuleId,
                "O recurso possui filhos: eles ficariam em outro módulo.", cancellationToken);
    }
}
