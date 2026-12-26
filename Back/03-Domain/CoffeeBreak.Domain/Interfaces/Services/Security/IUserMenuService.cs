using CoffeeBreak.Domain.Model.DTO.Security.Access;

namespace CoffeeBreak.Domain.Interfaces.Services.Security;

public interface IUserMenuService
{
    Task<UserMenuResponse> Get(Guid currentUserId, CancellationToken cancellationToken);
}
