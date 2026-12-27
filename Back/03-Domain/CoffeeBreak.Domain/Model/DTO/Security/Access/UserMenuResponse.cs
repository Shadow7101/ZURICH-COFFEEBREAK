namespace CoffeeBreak.Domain.Model.DTO.Security.Access;

/// <summary>Recurso ativo do catálogo, na ordem em que aparece no menu.</summary>
public record ResourceEntry(Guid Id, Guid? ParentId, string Module, string Name, string Url, string? Icon, bool IsMenu, string? ModuleIcon);

/// <summary>Item do menu. Id e ParentId montam a hierarquia.</summary>
public record MenuItem(Guid Id, Guid? ParentId, string Module, string Resource, string Url, string Icon, string ModuleIcon);

/// <summary>Uma ação liberada em um recurso, com a abrangência.</summary>
public record PermissionItem(Guid ResourceId, string Url, int SecurityActionId, int ScopeId);

/// <summary>
/// O que o frontend precisa para montar rotas, menu e botões. Serve só para exibir ou esconder:
/// quem autoriza é sempre a API, em cada chamada.
/// </summary>
public record UserMenuResponse(bool IsAdministrator, IReadOnlyList<MenuItem> Menu, IReadOnlyList<PermissionItem> Permissions,
    bool IsSupplier = false);
