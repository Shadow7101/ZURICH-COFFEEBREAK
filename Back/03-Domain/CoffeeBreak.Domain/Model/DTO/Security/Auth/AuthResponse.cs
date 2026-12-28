namespace CoffeeBreak.Domain.Model.DTO.Security.Auth;

/// <summary>Resposta do login e da troca de senha. O identificador da sessão vai somente no cookie.</summary>
public class AuthResponse
{
    public string CsrfToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public AuthUser User { get; set; } = new();
}

public class CsrfResponse
{
    public string CsrfToken { get; set; } = string.Empty;
}

/// <summary>Sessão recém-criada. <see cref="Token"/> é o valor do cookie e nunca sai no corpo da resposta.</summary>
public record SessionTicket(string Token, string CsrfToken, DateTime ExpiresAt, AuthUser? User);

/// <summary>Sessão válida da requisição. Sem usuário, é anônima.</summary>
public record SessionInfo(Guid Id, Guid? UserId, string CsrfToken, bool MustChangePassword);

public class AuthUser
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public bool MustChangePassword { get; set; }
}
