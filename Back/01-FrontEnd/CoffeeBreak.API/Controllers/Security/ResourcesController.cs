using CoffeeBreak.API.Controllers.Generic;
using CoffeeBreak.Domain.Interfaces.Services.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.ResourcesDTO;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Security;

[Route("api/resources")]
public class ResourcesController(IGenericService<ResourceRequest, ResourceResponse, ResourceShort, Guid> service)
    : KeyedController<ResourceRequest, ResourceResponse, ResourceShort, Guid>(service);
