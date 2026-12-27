using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Location;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Location;

public interface ICountriesRepository : IGenericRepository<CountryRequest, CountryResponse, CountryShort, int>;
