using CoffeeBreak.Domain.Model.Entities.Menu;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Model.DTO.Security.SecurityActionsDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Security;

public class SecurityActionRepository : ISecurityActionsRepository
{
    private readonly AppDbContext _context;
    public SecurityActionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> Create(SecurityActionRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        var entity = new SecurityAction { Id = (await _context.SecurityActions.MaxAsync(x => (int?)x.Id, cancellationToken) ?? 0) + 1 };
        Apply(entity, request);

        _context.SecurityActions.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(int Id, SecurityActionRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        Apply(entity, request);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(int Id, Guid deletedById, CancellationToken cancellationToken)
    {
        if (Id <= SecurityActionIds.Delete)
            throw new BusinessException("Registro de sistema não pode ser excluído.");

        var entity = await Find(Id, cancellationToken);
        _context.SecurityActions.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<SecurityActionShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.SecurityActions.AsQueryable().AsNoTracking();
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term));

        return await items
            .OrderBy(x => x.Id)
            .Select(x => new SecurityActionShort
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<SecurityActionResponse?> GetById(int Id, CancellationToken cancellationToken)
    {
        return await _context.SecurityActions
            .AsNoTracking()
            .Where(x => x.Id == Id)
            .Select(x => new SecurityActionResponse
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<SecurityAction> Find(int Id, CancellationToken cancellationToken)
        => await _context.SecurityActions.FirstOrDefaultAsync(x => x.Id == Id, cancellationToken)
            ?? throw new NotFoundException("SecurityAction not found");

    private static void Apply(SecurityAction entity, SecurityActionRequest request)
    {
        entity.Name = request.Name;
        entity.Description = request.Description;
    }
}
