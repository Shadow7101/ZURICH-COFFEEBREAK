using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Calendar;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Calendar;

public interface IHolidaysRepository : IGenericRepository<HolidayRequest, HolidayResponse, HolidayShort>;
