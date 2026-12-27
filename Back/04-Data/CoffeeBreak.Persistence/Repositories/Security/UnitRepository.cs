using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;
using CoffeeBreak.Domain.Model.DTO.Common;

namespace CoffeeBreak.Persistence.Repositories.Security;

public class UnitRepository : IUnitsRepository
{
    private readonly AppDbContext _context;
    public UnitRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Create(UnitRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await Validate(null, request, cancellationToken);

        var entity = new Unit
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            CreatedById = createdById
        };
        Apply(entity, request);

        _context.Units.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, UnitRequest request, Guid updatedById, CancellationToken cancellationToken)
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

        await _context.Teams.Forbid(x => x.UnitId == Id && !x.IsDeleted,
            "A unidade possui equipes. Exclua ou mova as equipes antes.", cancellationToken);
        await _context.UserUnits.Forbid(x => x.UnitId == Id && !x.User!.IsDeleted,
            "A unidade possui usuários vinculados.", cancellationToken);

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<UnitShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.VisibleUnits(query.RequireScope()).AsNoTracking();
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term) || x.Code!.Contains(term) || x.City!.Contains(term));

        return await items
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new UnitShort
            {
                Id = x.Id,
                Name = x.Name,
                Code = x.Code,
                City = x.City,
                State = x.State,
                ManagerName = x.Manager == null ? null : x.Manager.FirstName + " " + x.Manager.LastName,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<UnitResponse?> GetById(Guid Id, CancellationToken cancellationToken)
    {
        return await _context.Units
            .AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new UnitResponse
            {
                Id = x.Id,
                Version = x.RowVersion,
                Name = x.Name,
                Description = x.Description,
                Code = x.Code,
                City = x.City,
                State = x.State,
                ManagerId = x.ManagerId,
                ManagerName = x.Manager == null ? null : x.Manager.FirstName + " " + x.Manager.LastName,
                Teams = _context.Teams.Where(t => t.UnitId == x.Id && !t.IsDeleted).Select(t => new ItemDTO { Id = t.Id, Name = t.Name }).ToList(),
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Unit> Find(Guid Id, CancellationToken cancellationToken)
        => await _context.Units.FirstOrDefaultAsync(x => x.Id == Id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Unit not found");

    private static void Apply(Unit entity, UnitRequest request)
    {
        entity.Name = request.Name.Trim();
        entity.Description = request.Description ?? string.Empty; // coluna NOT NULL
        entity.Code = Clean(request.Code);
        entity.City = Clean(request.City);
        entity.State = Clean(request.State)?.ToUpperInvariant();
        entity.ManagerId = request.ManagerId;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task Validate(Guid? Id, UnitRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        await _context.Units.Forbid(x => x.Id != Id && x.Name == name && !x.IsDeleted,
            "Já existe uma unidade com este nome.", cancellationToken);

        if (Clean(request.Code) is { } code)
            await _context.Units.Forbid(x => x.Id != Id && x.Code == code && !x.IsDeleted,
                "Já existe uma unidade com este código.", cancellationToken);

        if (request.ManagerId is { } managerId &&
            !await _context.Users.AnyAsync(x => x.Id == managerId && !x.IsDeleted, cancellationToken))
            throw new BusinessException("Responsável não encontrado.");
    }
}
