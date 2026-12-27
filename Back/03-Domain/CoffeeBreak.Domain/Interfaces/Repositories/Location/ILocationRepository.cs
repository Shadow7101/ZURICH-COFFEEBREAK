using CoffeeBreak.Domain.Model.DTO.Location;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Location;

public interface ILocationRepository
{
    Task<List<CountryItem>> GetCountries(CancellationToken cancellationToken);
    Task<List<StateItem>> GetStates(int? countryId, CancellationToken cancellationToken);
}
