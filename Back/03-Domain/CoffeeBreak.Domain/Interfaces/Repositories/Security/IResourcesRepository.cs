using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Security.ResourcesDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Security;

public interface IResourcesRepository : IGenericRepository<ResourceRequest, ResourceResponse, ResourceShort>
{

}
