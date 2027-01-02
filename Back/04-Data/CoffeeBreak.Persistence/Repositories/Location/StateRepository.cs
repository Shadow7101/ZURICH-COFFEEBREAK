using CoffeeBreak.Domain.Interfaces.Repositories.Location;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Location;
using CoffeeBreak.Domain.Model.Entities.Location;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Location;

public class StateRepository(AppDbContext context) : IStatesRepository
{
    public async Task<int> Create(StateRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        if (request.Id < 1)
            throw new BusinessException("Informe o código numérico do estado.");
        await context.States.Forbid(x => x.Id == request.Id, "Já existe um estado com este código numérico.", cancellationToken);
        await Validate(request.Id, request, cancellationToken);

        var entity = new State { Id = request.Id };
        Apply(entity, request);
        context.States.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(int Id, StateRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        await Validate(Id, request, cancellationToken);
        // Mudar o país deixaria as unidades com estado de outro país.
        if (entity.CountryId != request.CountryId)
            await context.Units.Forbid(x => x.StateId == Id && !x.IsDeleted,
                "O estado está em uso por unidades: o país não pode mudar.", cancellationToken);

        Apply(entity, request);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(int Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        await context.Units.Forbid(x => x.StateId == Id && !x.IsDeleted, "O estado está em uso por unidades.", cancellationToken);

        // Unidades excluídas não podem prender o catálogo.
        foreach (var unit in await context.Units.Where(x => x.StateId == Id).ToListAsync(cancellationToken))
            unit.StateId = null;
        context.States.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<StateShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = context.States.AsNoTracking();
        if (query.LinkedCode is { } countryId)
            items = items.Where(x => x.CountryId == countryId);
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term) || x.Code.Contains(term) || x.Country!.Name.Contains(term));

        return await items
            .OrderBy(x => x.Country!.Name).ThenBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new StateShort
            {
                Id = x.Id, IsActive = x.IsActive,
                Name = x.Name,
                Code = x.Code,
                CountryId = x.CountryId,
                CountryName = x.Country!.Name
            })
            .ToPage(query, cancellationToken);
    }

    public Task<StateResponse?> GetById(int Id, CancellationToken cancellationToken)
        => context.States.AsNoTracking()
            .Where(x => x.Id == Id)
            .Select(x => new StateResponse
            {
                Id = x.Id, IsActive = x.IsActive,
                Name = x.Name,
                Code = x.Code,
                CountryId = x.CountryId,
                CountryName = x.Country!.Name
            })
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<State> Find(int Id, CancellationToken cancellationToken)
        => await context.States.FirstOrDefaultAsync(x => x.Id == Id, cancellationToken)
            ?? throw new NotFoundException("State not found");

    private static void Apply(State entity, StateRequest request)
    {
        entity.IsActive = request.IsActive ?? entity.IsActive;
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.ToUpperInvariant();
        entity.CountryId = request.CountryId;
    }

    private async Task Validate(int Id, StateRequest request, CancellationToken cancellationToken)
    {
        await context.Countries.Require(x => x.Id == request.CountryId, "País inexistente.", cancellationToken);

        var name = request.Name.Trim();
        await context.States.Forbid(x => x.Id != Id && x.CountryId == request.CountryId && x.Name == name,
            "Já existe um estado com este nome no país.", cancellationToken);
        await context.States.Forbid(x => x.Id != Id && x.CountryId == request.CountryId && x.Code == request.Code,
            "Já existe um estado com esta sigla no país.", cancellationToken);
    }
}
