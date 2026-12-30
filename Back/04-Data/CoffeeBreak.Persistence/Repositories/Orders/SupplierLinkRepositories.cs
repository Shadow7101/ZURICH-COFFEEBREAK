using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using CoffeeBreak.Domain.Model.Entities.Security;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Orders;

public class SupplierUnitRepository(AppDbContext context) : ISupplierUnitsRepository
{
    public async Task<SupplierUnitKey> Create(SupplierUnitRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await context.Suppliers.Require(x => x.Id == request.SupplierId && !x.IsDeleted, "Fornecedor inexistente.", cancellationToken);
        await context.Units.Require(x => x.Id == request.UnitId && !x.IsDeleted, "Unidade inexistente.", cancellationToken);
        await context.SupplierUnits.Forbid(x => x.SupplierId == request.SupplierId && x.UnitId == request.UnitId,
            "Associação já cadastrada.", cancellationToken);
        context.SupplierUnits.Add(new SupplierUnit
        {
            SupplierId = request.SupplierId,
            UnitId = request.UnitId,
            CreatedAt = DateTime.UtcNow,
            CreatedById = createdById
        });
        await context.SaveChangesAsync(cancellationToken);
        return new SupplierUnitKey(request.SupplierId, request.UnitId);
    }

    public Task Update(SupplierUnitKey Id, SupplierUnitRequest request, Guid updatedById, CancellationToken cancellationToken)
        => throw new BusinessException("Exclua o vínculo e crie outro.");

    public async Task Delete(SupplierUnitKey Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await context.SupplierUnits.FirstOrDefaultAsync(x => x.SupplierId == Id.SupplierId && x.UnitId == Id.UnitId, cancellationToken)
            ?? throw new NotFoundException("Vínculo não encontrado.");
        context.SupplierUnits.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<SupplierUnitShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = context.VisibleSupplierUnits(query.RequireScope()).AsNoTracking();
        if (query.Filter?.SupplierId is { } supplierId)
            items = items.Where(x => x.SupplierId == supplierId);
        if (query.Term is { } term)
            items = items.Where(x => x.Supplier!.Name.Contains(term) || x.Unit!.Name.Contains(term));

        return await items
            .OrderBy(x => x.Supplier!.Name).ThenBy(x => x.Unit!.Name).ThenBy(x => x.SupplierId).ThenBy(x => x.UnitId)
            .Select(x => new SupplierUnitShort { SupplierId = x.SupplierId, SupplierName = x.Supplier!.Name, UnitId = x.UnitId, UnitName = x.Unit!.Name })
            .ToPage(query, cancellationToken);
    }

    public async Task<SupplierUnitResponse?> GetById(SupplierUnitKey Id, CancellationToken cancellationToken)
        => await context.SupplierUnits.AsNoTracking()
            .Where(x => x.SupplierId == Id.SupplierId && x.UnitId == Id.UnitId)
            .Select(x => new SupplierUnitResponse { SupplierId = x.SupplierId, SupplierName = x.Supplier!.Name, UnitId = x.UnitId, UnitName = x.Unit!.Name })
            .FirstOrDefaultAsync(cancellationToken);
}

public class SupplierUserRepository(AppDbContext context) : ISupplierUsersRepository
{
    public async Task<SupplierUserKey> Create(SupplierUserRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await context.Suppliers.Require(x => x.Id == request.SupplierId && !x.IsDeleted, "Fornecedor inexistente.", cancellationToken);
        await context.Users.Require(x => x.Id == request.UserId && !x.IsDeleted, "Usuário inexistente.", cancellationToken);
        if (!await Eligible().AnyAsync(x => x.Id == request.UserId, cancellationToken))
            throw new BusinessException("Usuário com unidade, equipe ou perfil interno não pode ser de um fornecedor.");
        await context.Approvers.Forbid(x => x.SupplierId == request.SupplierId && x.UserId == request.UserId,
            "Associação já cadastrada.", cancellationToken);

        context.Approvers.Add(new Approver
        {
            SupplierId = request.SupplierId,
            UserId = request.UserId,
            CreatedAt = DateTime.UtcNow,
            CreatedById = createdById
        });
        await context.SaveChangesAsync(cancellationToken);
        return new SupplierUserKey(request.SupplierId, request.UserId);
    }

    public Task Update(SupplierUserKey Id, SupplierUserRequest request, Guid updatedById, CancellationToken cancellationToken)
        => throw new BusinessException("Exclua o vínculo e crie outro.");

    public async Task Delete(SupplierUserKey Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await context.Approvers.FirstOrDefaultAsync(x => x.SupplierId == Id.SupplierId && x.UserId == Id.UserId, cancellationToken)
            ?? throw new NotFoundException("Vínculo não encontrado.");
        context.Approvers.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<SupplierUserShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = context.VisibleSupplierUsers(query.RequireScope()).AsNoTracking();
        if (query.Filter?.SupplierId is { } supplierId)
            items = items.Where(x => x.SupplierId == supplierId);
        if (query.Term is { } term)
            items = items.Where(x => (x.User!.FirstName + " " + x.User!.LastName).Contains(term) || x.Supplier!.Name.Contains(term));

        return await items
            .OrderBy(x => x.User!.FirstName).ThenBy(x => x.UserId).ThenBy(x => x.SupplierId)
            .Select(x => new SupplierUserShort
            {
                SupplierId = x.SupplierId,
                SupplierName = x.Supplier!.Name,
                UserId = x.UserId,
                UserName = x.User!.FirstName + " " + x.User!.LastName,
                Email = x.User!.Email
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<SupplierUserResponse?> GetById(SupplierUserKey Id, CancellationToken cancellationToken)
        => await context.Approvers.AsNoTracking()
            .Where(x => x.SupplierId == Id.SupplierId && x.UserId == Id.UserId)
            .Select(x => new SupplierUserResponse
            {
                SupplierId = x.SupplierId,
                SupplierName = x.Supplier!.Name,
                UserId = x.UserId,
                UserName = x.User!.FirstName + " " + x.User!.LastName,
                Email = x.User!.Email
            })
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<SupplierUserCandidate>> GetCandidates(string? search, CancellationToken cancellationToken)
    {
        var users = Eligible().Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            users = users.Where(x => (x.FirstName + " " + x.LastName).Contains(term) || x.Email.Contains(term));
        }
        return await users
            .OrderBy(x => x.FirstName).ThenBy(x => x.Id)
            .Take(PageRequest.MaxPageSize)
            .Select(x => new SupplierUserCandidate { Id = x.Id, Name = x.FirstName + " " + x.LastName, Email = x.Email })
            .ToListAsync(cancellationToken);
    }

    /// <summary>Quem pode ser de um fornecedor: sem unidade, equipe, perfil Administrador nem o perfil Usuário.</summary>
    private IQueryable<User> Eligible()
        => context.Users.AsNoTracking().Where(x => !x.IsDeleted
            && !context.UserUnits.Any(m => m.UserId == x.Id)
            && !context.UserTeams.Any(m => m.UserId == x.Id)
            && !context.UserRoles.Any(m => m.UserId == x.Id
                && ProtectedAccounts.InternalRoleIds.Contains(m.RoleId)));
}

public class CoffeeBreakAccess(AppDbContext context) : ICoffeeBreakAccess
{
    public Task<bool> IsSupplierUser(Guid userId, CancellationToken cancellationToken)
        => context.Approvers.AnyAsync(x => x.UserId == userId, cancellationToken);

    public Task<bool> IsFacilities(Guid userId, CancellationToken cancellationToken)
        => context.UserRoles.AnyAsync(x => x.UserId == userId && x.RoleId == ProtectedAccounts.FacilitiesRoleId
            && !x.Role!.IsDeleted && x.Role.IsActive, cancellationToken);

    public Task<bool> IsLinkedToSupplier(Guid userId, Guid supplierId, CancellationToken cancellationToken)
        => context.Approvers.AnyAsync(x => x.UserId == userId && x.SupplierId == supplierId, cancellationToken);

    public Task<bool> SupplierInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => context.VisibleSuppliers(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> ProductInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => context.VisibleProducts(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> EventLocationInScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => context.VisibleEventLocations(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public Task<bool> UnitAllowed(ScopeFilter filter, Guid unitId, CancellationToken cancellationToken)
        => context.AllowedUnits(filter).AnyAsync(x => x.Id == unitId, cancellationToken);

    public async Task<(Guid SupplierId, int QuantityPerPerson)?> ProductOwner(Guid productId, CancellationToken cancellationToken)
    {
        var product = await context.Products.AsNoTracking()
            .Where(x => x.Id == productId)
            .Select(x => new { x.SupplierId, x.QuantityPerPerson })
            .FirstOrDefaultAsync(cancellationToken);
        return product == null ? null : (product.SupplierId, product.QuantityPerPerson);
    }
}
