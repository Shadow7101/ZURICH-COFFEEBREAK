using System.ComponentModel.DataAnnotations;
using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Model.DTO.Users.UserTokensDTO;

public class UserTokenRequest
{
    [Required]
    public Guid UserId { get; set; }
    [Required]
    public UserTokenType Type { get; set; }
    [StringLength(512, MinimumLength = 6)]
    public string? Token { get; set; }
    [Required]
    public DateTime ExpiresAt { get; set; }
    [StringLength(45)]
    public string? CreatedByIp { get; set; }
}
