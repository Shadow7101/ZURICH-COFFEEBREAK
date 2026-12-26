namespace CoffeeBreak.Domain.Model.Entities.Security;



/// <summary>
/// Tokens de uso único associados ao usuário (refresh token e código de recuperação de senha).
/// Apenas o HASH (SHA-256) do valor é persistido — o valor em claro nunca é gravado no banco.
/// </summary>
public class UserToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public UserTokenType Type { get; set; }
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    /// <summary>Preenchido quando o token é consumido (rotação/uso) ou revogado (logout, troca de senha).</summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>Tentativas inválidas de uso (relevante para códigos de recuperação).</summary>
    public int FailedAttempts { get; set; }

    public string? CreatedByIp { get; set; }

    public bool IsActive(DateTime utcNow) => RevokedAt is null && ExpiresAt > utcNow;
}
