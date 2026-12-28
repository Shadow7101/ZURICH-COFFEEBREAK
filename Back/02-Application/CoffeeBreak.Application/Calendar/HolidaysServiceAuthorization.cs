using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Calendar;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Calendar;

public class HolidaysServiceAuthorization(
    IGenericService<HolidayRequest, HolidayResponse, HolidayShort, Guid> inner, Authorizer authorizer)
    : AuthorizationDecorator<HolidayRequest, HolidayResponse, HolidayShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Holidays;

    /// <summary>Catálogo global, sem dono: gravar exige o escopo de todos os registros.</summary>
    protected override int MinimumScope(int securityActionId)
        => securityActionId is SecurityActionIds.Create or SecurityActionIds.Update or SecurityActionIds.Delete
            ? ScopeIds.Tenant
            : ScopeIds.Own;
}
