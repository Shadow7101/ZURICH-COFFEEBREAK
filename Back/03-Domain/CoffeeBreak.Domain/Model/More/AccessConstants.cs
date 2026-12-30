using CoffeeBreak.Domain.Model.Seed;

namespace CoffeeBreak.Domain.Model.More;

/// <summary>Ids de Scope (seed), do menor para o maior alcance. Cada nível inclui os anteriores.</summary>
public static class ScopeIds
{
    /// <summary>Sem acesso: não é gravado, é a ausência de privilégio.</summary>
    public const int None = 0;
    public const int Own = 1, Team = 2, Unit = 3, Tenant = 4;
}

/// <summary>Ids de SecurityAction (seed) usados pelos decorators de autorização.</summary>
public static class SecurityActionIds
{
    public const int List = 1, Read = 2, Create = 3, Update = 4, Delete = 5, Approve = 6, Receive = 7;
}

/// <summary>Chaves (Resource.Url) dos recursos protegidos.</summary>
public static class ResourceKeys
{
    public const string Users = "/users", Roles = "/roles", Units = "/units", Teams = "/teams", Modules = "/modules",
        Resources = "/resources", Privileges = "/privileges", Scopes = "/scopes",
        SecurityActions = "/security-actions", UserRoles = "/user-roles", UserTeams = "/user-teams",
        UserUnits = "/user-units", UserTokens = "/user-tokens",
        Countries = "/countries", States = "/states", Holidays = "/holidays",
        Orders = "/orders", Products = "/products", Suppliers = "/suppliers", EventLocations = "/event-locations",
        Brands = "/brands", Categories = "/categories", SupplierUnits = "/supplier-units", SupplierUsers = "/supplier-users";
}

/// <summary>Catálogo de sistema (o que o seed grava): base da autorização, só o Administrador o altera.</summary>
public static class SystemCatalog
{
    public static bool IsSystemModule(Guid id) => Menus.Modules.Any(m => m.Id == id);

    public static bool IsSystemResource(Guid id) => Menus.Resources.Any(r => r.Id == id);
}
