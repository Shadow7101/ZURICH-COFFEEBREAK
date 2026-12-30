using CoffeeBreak.Domain.Interfaces.Repositories.Generic;
using CoffeeBreak.Domain.Model.DTO.Users.RoleTagsDTO;

namespace CoffeeBreak.Domain.Interfaces.Repositories.Users;

public interface IRoleTagsRepository : IGenericRepository<RoleTagRequest, RoleTagResponse, RoleTagShort>;
