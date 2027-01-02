using CoffeeBreak.Domain.Interfaces.Repositories.Location;
using CoffeeBreak.Domain.Model.DTO.Location;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Location;

public class LocationRepository(AppDbContext context) : ILocationRepository
{
    public Task<List<CountryItem>> GetCountries(CancellationToken cancellationToken)
        => context.Countries.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new CountryItem(x.Id, x.Name, x.Code, x.IsActive))
            .ToListAsync(cancellationToken);

    public Task<List<StateItem>> GetStates(int? countryId, CancellationToken cancellationToken)
        => context.States.AsNoTracking()
            .Where(x => countryId == null || x.CountryId == countryId)
            .OrderBy(x => x.Name)
            .Select(x => new StateItem(x.Id, x.Name, x.Code, x.CountryId, x.IsActive && x.Country!.IsActive))
            .ToListAsync(cancellationToken);
}
