using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

/// <summary>
/// Uma importação de produtos: a prévia e, depois de confirmada, o registro do que foi feito. O Id é a chave de
/// idempotência do processamento (confirmar de novo devolve o mesmo resultado), diferente da chave de sincronização
/// de cada produto, que é o Id do produto.
/// </summary>
public class ProductImport
{
    public Guid Id { get; set; }
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    public DateTime CreatedAt { get; set; }
    public Guid CreatedById { get; set; }
    public User? CreatedBy { get; set; }

    /// <summary>Nulo enquanto é só prévia.</summary>
    public DateTime? AppliedAt { get; set; }

    public string FileName { get; set; } = string.Empty;

    /// <summary>SHA-256 do arquivo, para reconhecer a reimportação.</summary>
    public string FileHash { get; set; } = string.Empty;

    /// <summary>O arquivo, guardado só até a confirmação.</summary>
    public byte[]? Content { get; set; }

    /// <summary>Resultado por linha, em JSON.</summary>
    public string Result { get; set; } = "[]";

    public int NewCount { get; set; }
    public int UpdatedCount { get; set; }
    public int UnchangedCount { get; set; }
    public int InvalidCount { get; set; }
    public int DuplicateCount { get; set; }

    public byte[] RowVersion { get; set; } = [];
}
