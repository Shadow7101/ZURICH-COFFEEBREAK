using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Model.Entities.Audit;

/// <summary>
/// Uma alteração de um registro monitorado. É gravada junto com a alteração e nunca muda depois. Cada tabela
/// monitorada tem a própria classe e tabela de histórico.
/// </summary>
public abstract class ChangeHistory
{
    public Guid Id { get; set; }

    /// <summary>O registro alterado.</summary>
    public Guid RecordId { get; set; }

    /// <summary>Versão criada por esta alteração. A 1 é o cadastro como estava antes da primeira.</summary>
    public int Version { get; set; }

    /// <summary>JSON com os campos monitorados antes da alteração.</summary>
    public string PreviousData { get; set; } = string.Empty;

    /// <summary>JSON com os campos monitorados depois da alteração.</summary>
    public string NewData { get; set; } = string.Empty;

    /// <summary>JSON com os nomes dos campos alterados.</summary>
    public string ChangedFields { get; set; } = string.Empty;

    public Guid ChangedById { get; set; }
    public User? ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; }
}

public class UserHistory : ChangeHistory;
