using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.RoleTagsDTO;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Users;

/// <summary>As tags (chips) fazem parte da tela de perfis e usam as permissões dela.</summary>
public class RoleTagsServiceAuthorization(
    IGenericService<RoleTagRequest, RoleTagResponse, RoleTagShort, Guid> inner, Authorizer authorizer)
    : AuthorizationDecorator<RoleTagRequest, RoleTagResponse, RoleTagShort, Guid>(inner, authorizer)
{
    protected override string Resource => ResourceKeys.Roles;

    /// <summary>Catálogo global, sem dono: gravar exige o escopo de todos os registros.</summary>
    protected override int MinimumScope(int securityActionId)
        => securityActionId is SecurityActionIds.Create or SecurityActionIds.Update or SecurityActionIds.Delete
            ? ScopeIds.Tenant
            : ScopeIds.Own;
}
