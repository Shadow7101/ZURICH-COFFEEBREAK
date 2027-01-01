using CoffeeBreak.Application.Calendar;
using CoffeeBreak.Domain.Interfaces.Repositories.Calendar;
using CoffeeBreak.Domain.Model.DTO.Calendar;
using CoffeeBreak.Persistence.Repositories.Calendar;
﻿using CoffeeBreak.Application.Security;
using CoffeeBreak.Application.Common;
using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Application.Security.Decorators.Auth;
using CoffeeBreak.Application.Users;
using CoffeeBreak.Persistence;
using CoffeeBreak.Persistence.Repositories.Security;
using CoffeeBreak.Persistence.Repositories.Users;
using CoffeeBreak.Domain.Interfaces.Repositories.Security;
using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Application.Orders;
using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Persistence.Repositories.Orders;
using CoffeeBreak.Application.Location;
using CoffeeBreak.Domain.Interfaces.Repositories.Location;
using CoffeeBreak.Domain.Model.DTO.Location;
using CoffeeBreak.Persistence.Repositories.Location;
using CoffeeBreak.Domain.Interfaces.Repositories.Users;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Security;
using CoffeeBreak.Domain.Interfaces.Services.Users;
using CoffeeBreak.Domain.Model.DTO.Security.TeamsDTO;
using CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;
using CoffeeBreak.Domain.Model.DTO.Security.ModulesDTO;
using CoffeeBreak.Domain.Model.DTO.Security.PrivilegesDTO;
using CoffeeBreak.Domain.Model.DTO.Security.ResourcesDTO;
using CoffeeBreak.Domain.Model.DTO.Security.ScopesDTO;
using CoffeeBreak.Domain.Model.DTO.Security.SecurityActionsDTO;
using CoffeeBreak.Domain.Model.DTO.Users.RoleTagsDTO;
using CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UserRolesDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UserTeamsDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UserTokensDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UserUnitsDTO;
using CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CoffeeBreak.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
        services.AddMemoryCache();
        services.AddSingleton<DataCache>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<AuthService>();
        services.AddScoped<IAuthService>(sp => new AuthServiceCache(sp.GetRequiredService<AuthService>(), sp.GetRequiredService<DataCache>()));
        services.AddScoped<IAccessRepository, AccessRepository>();
        services.AddScoped<Authorizer>();
        services.AddScoped<IUserMenuService, UserMenuService>();

        #region [Organização]
        services.AddScoped<ILocationRepository, LocationRepository>();

        services.AddScoped<ICountriesRepository, CountryRepository>();
        services.AddCrud<CountryRequest, CountryResponse, CountryShort, int, CountriesServiceAuthorization>(
            sp => sp.GetRequiredService<ICountriesRepository>());

        services.AddScoped<IStatesRepository, StateRepository>();
        services.AddCrud<StateRequest, StateResponse, StateShort, int, StatesServiceAuthorization>(
            sp => sp.GetRequiredService<IStatesRepository>());

        services.AddScoped<IUnitsRepository, UnitRepository>();
        services.AddCrud<UnitRequest, UnitResponse, UnitShort, Guid, UnitsServiceAuthorization>(
            sp => sp.GetRequiredService<IUnitsRepository>());

        services.AddScoped<ITeamsRepository, TeamRepository>();
        services.AddCrud<TeamRequest, TeamResponse, TeamShort, Guid, TeamsServiceAuthorization>(
            sp => sp.GetRequiredService<ITeamsRepository>());

        #endregion

        #region [Security]
        services.AddScoped<IModulesRepository, ModuleRepository>();
        services.AddCrud<ModuleRequest, ModuleResponse, ModuleShort, Guid, ModulesServiceAuthorization>(
            sp => sp.GetRequiredService<IModulesRepository>());

        services.AddScoped<IResourcesRepository, ResourceRepository>();
        services.AddCrud<ResourceRequest, ResourceResponse, ResourceShort, Guid, ResourcesServiceAuthorization>(
            sp => sp.GetRequiredService<IResourcesRepository>());

        services.AddScoped<IPrivilegesRepository, PrivilegeRepository>();
        services.AddCrud<PrivilegeRequest, PrivilegeResponse, PrivilegeShort, Guid, PrivilegesServiceAuthorization>(
            sp => sp.GetRequiredService<IPrivilegesRepository>());

        services.AddScoped<IScopesRepository, ScopeRepository>();
        services.AddCrud<ScopeRequest, ScopeResponse, ScopeShort, int, ScopesServiceAuthorization>(
            sp => sp.GetRequiredService<IScopesRepository>());

        services.AddScoped<ISecurityActionsRepository, SecurityActionRepository>();
        services.AddCrud<SecurityActionRequest, SecurityActionResponse, SecurityActionShort, int, SecurityActionsServiceAuthorization>(
            sp => sp.GetRequiredService<ISecurityActionsRepository>());
        #endregion

        #region [Users]
        services.AddScoped<IRolesRepository, RoleRepository>();
        services.AddCrud<RoleRequest, RoleResponse, RoleShort, Guid, RolesServiceAuthorization>(
            sp => sp.GetRequiredService<IRolesRepository>());

        services.AddScoped<IRoleTagsRepository, RoleTagsRepository>();
        services.AddCrud<RoleTagRequest, RoleTagResponse, RoleTagShort, Guid, RoleTagsServiceAuthorization>(
            sp => sp.GetRequiredService<IRoleTagsRepository>());

        services.AddScoped<IUsersRepository, UserRepository>();
        services.AddCrud<UserRequest, UserResponse, UserShort, Guid, UsersServiceAuthorization>(
            sp => sp.GetRequiredService<IUsersRepository>(), sessionData: true);

        services.AddScoped<IUserBlockService, UserBlockService>();
        services.AddScoped<UserHistoryService>();
        services.AddScoped<IUserRolesRepository, UserRoleRepository>();
        services.AddCrud<UserRoleRequest, UserRoleResponse, UserRoleShort, UserRoleKey, UserRolesServiceAuthorization>(
            sp => sp.GetRequiredService<IUserRolesRepository>());

        services.AddScoped<IUserTeamsRepository, UserTeamRepository>();
        services.AddCrud<UserTeamRequest, UserTeamResponse, UserTeamShort, UserTeamKey, UserTeamsServiceAuthorization>(
            sp => sp.GetRequiredService<IUserTeamsRepository>());

        services.AddScoped<IUserUnitsRepository, UserUnitRepository>();
        services.AddCrud<UserUnitRequest, UserUnitResponse, UserUnitShort, UserUnitKey, UserUnitsServiceAuthorization>(
            sp => sp.GetRequiredService<IUserUnitsRepository>());

        services.AddScoped<IUserTokensRepository, UserTokenRepository>();
        services.AddCrud<UserTokenRequest, UserTokenResponse, UserTokenShort, Guid, UserTokensServiceAuthorization>(
            sp => sp.GetRequiredService<IUserTokensRepository>(), sessionData: true);
        #endregion

        #region [Calendar]
        services.AddScoped<IHolidaysRepository, HolidayRepository>();
        services.AddCrud<HolidayRequest, HolidayResponse, HolidayShort, Guid, HolidaysServiceAuthorization>(
            sp => sp.GetRequiredService<IHolidaysRepository>());
        #endregion

        #region [Coffee Break]
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ICoffeeBreakAccess, CoffeeBreakAccess>();

        services.AddScoped<IBrandsRepository, BrandRepository>();
        services.AddCrud<BrandRequest, BrandResponse, BrandShort, Guid, BrandsServiceAuthorization>(
            sp => sp.GetRequiredService<IBrandsRepository>());

        services.AddScoped<ICategoriesRepository, CategoryRepository>();
        services.AddCrud<CategoryRequest, CategoryResponse, CategoryShort, Guid, CategoriesServiceAuthorization>(
            sp => sp.GetRequiredService<ICategoriesRepository>());

        services.AddScoped<ISuppliersRepository, SupplierRepository>();
        services.AddCrud<SupplierRequest, SupplierResponse, SupplierShort, Guid, SuppliersServiceAuthorization>(
            sp => sp.GetRequiredService<ISuppliersRepository>());

        services.AddScoped<IEventLocationsRepository, EventLocationRepository>();
        services.AddCrud<EventLocationRequest, EventLocationResponse, EventLocationShort, Guid, EventLocationsServiceAuthorization>(
            sp => sp.GetRequiredService<IEventLocationsRepository>());

        services.AddScoped<IProductsRepository, ProductRepository>();
        services.AddCrud<ProductRequest, ProductResponse, ProductShort, Guid, ProductsServiceAuthorization>(
            sp => sp.GetRequiredService<IProductsRepository>());
        services.AddScoped<ProductOptionsService>();
        services.AddScoped<ProductImageService>();
        services.AddScoped<IProductImportRepository, ProductImportRepository>();
        services.AddScoped<ProductImportService>();

        services.AddScoped<ISupplierUnitsRepository, SupplierUnitRepository>();
        services.AddCrud<SupplierUnitRequest, SupplierUnitResponse, SupplierUnitShort, SupplierUnitKey, SupplierUnitsServiceAuthorization>(
            sp => sp.GetRequiredService<ISupplierUnitsRepository>());

        services.AddScoped<ISupplierUsersRepository, SupplierUserRepository>();
        services.AddCrud<SupplierUserRequest, SupplierUserResponse, SupplierUserShort, SupplierUserKey, SupplierUsersServiceAuthorization>(
            sp => sp.GetRequiredService<ISupplierUsersRepository>());

        services.AddScoped<IOrdersRepository, OrderRepository>();
        services.AddScoped<OrderService>();
        #endregion

        return services;
    }

    /// <summary>
    /// Monta a cadeia de um cadastro. A chamada passa primeiro pela autorização, depois pelo cache
    /// e por último chega ao banco.
    /// </summary>
    private static void AddCrud<TRequest, TResponse, TShort, TKey, TAuthorization>(this IServiceCollection services,
        Func<IServiceProvider, IGenericRepository<TRequest, TResponse, TShort, TKey>> repository, bool sessionData = false)
        where TRequest : class
        where TResponse : class
        where TAuthorization : AuthorizationDecorator<TRequest, TResponse, TShort, TKey>
    {
        services.AddScoped<IGenericService<TRequest, TResponse, TShort, TKey>>(sp =>
        {
            var database = new GenericService<TRequest, TResponse, TShort, TKey>(repository(sp));
            var cache = new CacheDecorator<TRequest, TResponse, TShort, TKey>(database, sp.GetRequiredService<DataCache>(), sessionData);
            return ActivatorUtilities.CreateInstance<TAuthorization>(sp, cache);
        });
    }
}
