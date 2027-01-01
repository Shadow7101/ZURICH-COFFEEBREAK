using CoffeeBreak.Domain.Model.Entities.Generic;

namespace CoffeeBreak.Domain.Model.Entities.Security;

public class User : BaseEntity, IAuditableEntity
{
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>Senha temporária (recuperação/redefinição por admin): o usuário precisa trocá-la antes de usar o sistema.</summary>
    public bool MustChangePassword { get; set; }

    public string Position { get; set; } = string.Empty;

    /// <summary>Celular com DDD. Opcional.</summary>
    public string? MobilePhone { get; set; }

    public DateOnly? BirthDate { get; set; }

    /// <summary>Só os dígitos. Opcional.</summary>
    public string? Cpf { get; set; }

    /// <summary>Tentativas consecutivas de login com senha inválida (zera no login bem-sucedido).</summary>
    public int FailedLoginAttempts { get; set; }

    /// <summary>Conta bloqueada até esta data (UTC) por excesso de tentativas inválidas.</summary>
    public DateTime? LockoutEnd { get; set; }

    public DateTime? LastLoginAt { get; set; }

    /// <summary>Muda sempre que a senha é alterada; tokens de acesso emitidos antes da troca deixam de ser aceitos.</summary>
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();

    public IEnumerable<UserRole> Roles { get; set; } = new List<UserRole>();

    public IEnumerable<UserTeam> Teams { get; set; } = new List<UserTeam>();

    public IEnumerable<UserUnit> Units { get; set; } = new List<UserUnit>();

    /// <summary>Sessões e códigos de recuperação de senha.</summary>
    public IEnumerable<UserToken> Tokens { get; set; } = new List<UserToken>();

    public bool IsLockedOut(DateTime utcNow) => LockoutEnd.HasValue && LockoutEnd.Value > utcNow;
}
