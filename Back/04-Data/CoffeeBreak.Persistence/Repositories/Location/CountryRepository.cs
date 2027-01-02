using CoffeeBreak.Domain.Interfaces.Repositories.Location;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.DTO.Location;
using CoffeeBreak.Domain.Model.Entities.Location;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Location;

public class CountryRepository(AppDbContext context) : ICountriesRepository
{
    public async Task<int> Create(CountryRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        if (request.Id is < 1 or > 999)
            throw new BusinessException("Informe o código numérico do país, de 1 a 999.");
        await context.Countries.Forbid(x => x.Id == request.Id, "Já existe um país com este código numérico.", cancellationToken);
        await Validate(request.Id, request, cancellationToken);

        var entity = new Country { Id = request.Id };
        Apply(entity, request);
        context.Countries.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(int Id, CountryRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        await Validate(Id, request, cancellationToken);
        Apply(entity, request);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(int Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        await context.States.Forbid(x => x.CountryId == Id, "O país possui estados.", cancellationToken);
        await context.Units.Forbid(x => x.CountryId == Id && !x.IsDeleted, "O país está em uso por unidades.", cancellationToken);

        // Unidades excluídas não podem prender o catálogo.
        foreach (var unit in await context.Units.Where(x => x.CountryId == Id).ToListAsync(cancellationToken))
            unit.CountryId = null;
        context.Countries.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<CountryShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        var items = context.Countries.AsNoTracking();
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term) || x.Code.Contains(term));

        return await items
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new CountryShort { Id = x.Id, IsActive = x.IsActive, Name = x.Name, Code = x.Code })
            .ToPage(query, cancellationToken);
    }

    public Task<CountryResponse?> GetById(int Id, CancellationToken cancellationToken)
        => context.Countries.AsNoTracking()
            .Where(x => x.Id == Id)
            .Select(x => new CountryResponse { Id = x.Id, IsActive = x.IsActive, Name = x.Name, Code = x.Code })
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<Country> Find(int Id, CancellationToken cancellationToken)
        => await context.Countries.FirstOrDefaultAsync(x => x.Id == Id, cancellationToken)
            ?? throw new NotFoundException("Country not found");

    private static void Apply(Country entity, CountryRequest request)
    {
        entity.IsActive = request.IsActive ?? entity.IsActive;
        entity.Name = request.Name.Trim();
        entity.Code = request.Code.ToUpperInvariant();
    }

    private async Task Validate(int Id, CountryRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        await context.Countries.Forbid(x => x.Id != Id && x.Name == name, "Já existe um país com este nome.", cancellationToken);
        await context.Countries.Forbid(x => x.Id != Id && x.Code == request.Code, "Já existe um país com esta sigla.", cancellationToken);
    }
}
