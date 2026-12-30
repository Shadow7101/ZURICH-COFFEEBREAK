using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.RoleTagsDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Users;

[Route("api/role-tags")]
public class RoleTagsController(IGenericService<RoleTagRequest, RoleTagResponse, RoleTagShort, Guid> service)
    : KeyedController<RoleTagRequest, RoleTagResponse, RoleTagShort, Guid>(service);
