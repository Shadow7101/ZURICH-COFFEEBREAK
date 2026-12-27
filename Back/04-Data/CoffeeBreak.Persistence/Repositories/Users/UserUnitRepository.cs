using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Interfaces.Repositories.Users;
using CoffeeBreak.Domain.Model.DTO.Users.UserUnitsDTO;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Users;

public class UserUnitRepository : IUserUnitsRepository
{
    private readonly AppDbContext _context;
    public UserUnitRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<UserUnitKey> Create(UserUnitRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        var id = new UserUnitKey(request.UserId, request.UnitId);
        await EnsureReferences(id, cancellationToken);
        await EnsureNotDuplicated(id, cancellationToken);

        _context.UserUnits.Add(NewEntity(id, createdById));
        await _context.SaveChangesAsync(cancellationToken);
        return id;
    }

    /// <summary>Como todos os campos fazem parte da chave, alterar significa trocar a associação.</summary>
    public async Task Update(UserUnitKey Id, UserUnitRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        var newId = new UserUnitKey(request.UserId, request.UnitId);
        if (newId == Id)
            return;

        await EnsureReferences(newId, cancellationToken);
        await EnsureNotDuplicated(newId, cancellationToken);
        _context.UserUnits.Remove(entity);
        _context.UserUnits.Add(NewEntity(newId, updatedById));
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(UserUnitKey Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        _context.UserUnits.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<UserUnitShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = _context.VisibleUserUnits(query.RequireScope()).AsNoTracking();
        if (query.LinkedId is { } unitId)
            items = items.Where(x => x.UnitId == unitId);
        if (query.Term is { } term)
            items = items.Where(x => (x.User!.FirstName + " " + x.User!.LastName).Contains(term) || x.Unit!.Name.Contains(term));

        return await items
            .OrderBy(x => x.User!.FirstName).ThenBy(x => x.UserId).ThenBy(x => x.UnitId)
            .Select(x => new UserUnitShort
            {
                UserId = x.UserId,
                UserName = x.User!.FirstName + " " + x.User!.LastName,
                UnitId = x.UnitId,
                UnitName = x.Unit!.Name,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<UserUnitResponse?> GetById(UserUnitKey Id, CancellationToken cancellationToken)
    {
        return await _context.UserUnits
            .AsNoTracking()
            .Where(x => x.UserId == Id.UserId && x.UnitId == Id.UnitId)
            .Select(x => new UserUnitResponse
            {
                UserId = x.UserId,
                UserName = x.User!.FirstName + " " + x.User!.LastName,
                UnitId = x.UnitId,
                UnitName = x.Unit!.Name,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<UserUnit> Find(UserUnitKey Id, CancellationToken cancellationToken)
        => await _context.UserUnits.FirstOrDefaultAsync(x => x.UserId == Id.UserId && x.UnitId == Id.UnitId, cancellationToken)
            ?? throw new NotFoundException("UserUnit not found");

    private async Task EnsureReferences(UserUnitKey Id, CancellationToken cancellationToken)
    {
        await _context.Users.Require(x => x.Id == Id.UserId && !x.IsDeleted,
            "Usuário inexistente.", cancellationToken);
        await _context.Approvers.Forbid(x => x.UserId == Id.UserId,
            "Usuário de fornecedor não pode ter unidade nem equipe.", cancellationToken);
        await _context.Units.Require(x => x.Id == Id.UnitId && !x.IsDeleted,
            "Unidade inexistente.", cancellationToken);
    }

    private async Task EnsureNotDuplicated(UserUnitKey Id, CancellationToken cancellationToken)
    {
        if (await _context.UserUnits.AnyAsync(x => x.UserId == Id.UserId && x.UnitId == Id.UnitId, cancellationToken))
            throw new BusinessException("Associação já cadastrada.");
    }

    private static UserUnit NewEntity(UserUnitKey Id, Guid createdById) => new()
    {
        UserId = Id.UserId,
        UnitId = Id.UnitId,
        CreatedAt = DateTime.UtcNow,
        CreatedById = createdById
    };
}
