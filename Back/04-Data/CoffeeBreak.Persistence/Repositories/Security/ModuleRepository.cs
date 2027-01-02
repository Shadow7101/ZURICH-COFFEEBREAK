using CoffeeBreak.Domain.Model.Entities.Menu;
using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Model.DTO.Security.ModulesDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;
using CoffeeBreak.Domain.Model.DTO.Common;

namespace CoffeeBreak.Persistence.Repositories.Security;

public class ModuleRepository : IModulesRepository
{
    private readonly AppDbContext _context;
    public ModuleRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Create(ModuleRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await Validate(null, request, cancellationToken);

        var entity = new Module
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            CreatedById = createdById
        };
        Apply(entity, request);

        _context.Modules.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, ModuleRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.EnsureVersion(request.Version);
        await Validate(Id, request, cancellationToken);

        if (request.IsActive == false && await _context.Resources.AnyAsync(
                x => x.ModuleId == Id && !x.IsDeleted && (x.Url == ResourceKeys.Resources || x.Url == ResourceKeys.Modules), cancellationToken))
            throw new BusinessException("Não é possível desabilitar os cadastros de módulos e recursos: não haveria como habilitar de volta.");
        Apply(entity, request);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);

        await _context.Resources.Forbid(x => x.ModuleId == Id && !x.IsDeleted,
            "O módulo possui recursos.", cancellationToken);

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<ModuleShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.VisibleModules(query.RequireScope()).AsNoTracking();
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term));

        return await items
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new ModuleShort
            {
                Id = x.Id, IsActive = x.IsActive,
                Name = x.Name,
                Icon = x.Icon,
                DisplayOrder = x.DisplayOrder,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<ModuleResponse?> GetById(Guid Id, CancellationToken cancellationToken)
    {
        return await _context.Modules
            .AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new ModuleResponse
            {
                Id = x.Id, IsActive = x.IsActive,
                Version = x.RowVersion,
                Name = x.Name,
                Description = x.Description,
                Icon = x.Icon,
                DisplayOrder = x.DisplayOrder,
                Resources = x.Resources.Where(r => !r.IsDeleted).Select(r => new ItemDTO { Id = r.Id, Name = r.Name }).ToList(),
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Module> Find(Guid Id, CancellationToken cancellationToken)
        => await _context.Modules.FirstOrDefaultAsync(x => x.Id == Id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Module not found");

    private static void Apply(Module entity, ModuleRequest request)
    {
        entity.IsActive = request.IsActive ?? entity.IsActive;
        entity.Name = request.Name.Trim();
        entity.Description = request.Description ?? string.Empty; // coluna NOT NULL
        entity.Icon = request.Icon ?? string.Empty; // coluna NOT NULL
        entity.DisplayOrder = request.DisplayOrder;
    }

    /// <summary>O menu agrupa os recursos pelo nome do módulo: nomes repetidos juntariam dois módulos.</summary>
    private Task Validate(Guid? Id, ModuleRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        return _context.Modules.Forbid(x => !x.IsDeleted && x.Id != Id && x.Name == name,
            "Já existe um módulo com esse nome.", cancellationToken);
    }
}
