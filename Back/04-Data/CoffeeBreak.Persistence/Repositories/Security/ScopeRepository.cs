using CoffeeBreak.Domain.Model.Entities.Menu;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Model.DTO.Security.ScopesDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Security;

public class ScopeRepository : IScopesRepository
{
    private readonly AppDbContext _context;
    public ScopeRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> Create(ScopeRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        var entity = new Scope { Id = (await _context.Scopes.MaxAsync(x => (int?)x.Id, cancellationToken) ?? 0) + 1 };
        Apply(entity, request);

        _context.Scopes.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(int Id, ScopeRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        Apply(entity, request);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(int Id, Guid deletedById, CancellationToken cancellationToken)
    {
        if (Id <= ScopeIds.Tenant)
            throw new BusinessException("Registro de sistema não pode ser excluído.");

        var entity = await Find(Id, cancellationToken);
        _context.Scopes.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<ScopeShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.Scopes.AsQueryable().AsNoTracking();
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term));

        return await items
            .OrderBy(x => x.Id)
            .Select(x => new ScopeShort
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<ScopeResponse?> GetById(int Id, CancellationToken cancellationToken)
    {
        return await _context.Scopes
            .AsNoTracking()
            .Where(x => x.Id == Id)
            .Select(x => new ScopeResponse
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Scope> Find(int Id, CancellationToken cancellationToken)
        => await _context.Scopes.FirstOrDefaultAsync(x => x.Id == Id, cancellationToken)
            ?? throw new NotFoundException("Scope not found");

    private static void Apply(Scope entity, ScopeRequest request)
    {
        entity.Name = request.Name;
        entity.Description = request.Description;
    }
}
