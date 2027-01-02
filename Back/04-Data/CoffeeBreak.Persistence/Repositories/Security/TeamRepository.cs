using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Model.DTO.Security.TeamsDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Security;

public class TeamRepository : ITeamsRepository
{
    private readonly AppDbContext _context;
    public TeamRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Create(TeamRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await Validate(null, request, cancellationToken);

        var entity = new Team
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            CreatedById = createdById
        };
        Apply(entity, request);

        _context.Teams.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, TeamRequest request, Guid updatedById, CancellationToken cancellationToken)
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

        await _context.UserTeams.Forbid(x => x.TeamId == Id && !x.User!.IsDeleted,
            "A equipe possui usuários vinculados.", cancellationToken);

        await _context.Orders.Forbid(x => x.TeamId == Id, "A equipe possui pedidos.", cancellationToken);

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<TeamShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.VisibleTeams(query.RequireScope()).AsNoTracking();
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term) || x.Unit!.Name.Contains(term));

        return await items
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new TeamShort
            {
                Id = x.Id, IsActive = x.IsActive,
                Name = x.Name,
                UnitName = x.Unit!.Name,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<TeamResponse?> GetById(Guid Id, CancellationToken cancellationToken)
    {
        return await _context.Teams
            .AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new TeamResponse
            {
                Id = x.Id, IsActive = x.IsActive,
                Version = x.RowVersion,
                Name = x.Name,
                Description = x.Description,
                UnitId = x.UnitId,
                UnitName = x.Unit!.Name,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Team> Find(Guid Id, CancellationToken cancellationToken)
        => await _context.Teams.FirstOrDefaultAsync(x => x.Id == Id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Team not found");

    private static void Apply(Team entity, TeamRequest request)
    {
        entity.IsActive = request.IsActive ?? entity.IsActive;
        entity.Name = request.Name.Trim();
        entity.Description = request.Description ?? string.Empty; // coluna NOT NULL
        entity.UnitId = request.UnitId;
    }

    private async Task Validate(Guid? Id, TeamRequest request, CancellationToken cancellationToken)
    {
        await _context.Units.Require(x => x.Id == request.UnitId && !x.IsDeleted,
            "Unidade inexistente.", cancellationToken);

        var name = request.Name.Trim();
        await _context.Teams.Forbid(x => x.Id != Id && x.UnitId == request.UnitId && x.Name == name && !x.IsDeleted,
            "Já existe uma equipe com este nome na unidade.", cancellationToken);
    }
}
