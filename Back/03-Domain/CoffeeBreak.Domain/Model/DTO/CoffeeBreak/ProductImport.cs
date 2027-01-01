namespace CoffeeBreak.Domain.Model.DTO.CoffeeBreak;

public enum ProductImportStatus { New = 1, Update = 2, Unchanged = 3, Invalid = 4, Duplicate = 5 }

public record ProductFieldChange(string Field, string From, string To);

public class ProductImportRow
{
    /// <summary>Número da linha na planilha; o cabeçalho é a 1.</summary>
    public int Line { get; set; }
    public string Name { get; set; } = string.Empty;
    public ProductImportStatus Status { get; set; }
    public Guid? ProductId { get; set; }
    public List<string> Messages { get; set; } = [];
    public List<ProductFieldChange> Changes { get; set; } = [];
}

public class ProductImportShort
{
    public Guid Id { get; set; }
    public Guid SupplierId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    /// <summary>Nulo enquanto é só prévia.</summary>
    public DateTime? AppliedAt { get; set; }
    public int NewCount { get; set; }
    public int UpdatedCount { get; set; }
    public int UnchangedCount { get; set; }
    public int InvalidCount { get; set; }
    public int DuplicateCount { get; set; }
}

public class ProductImportResponse : ProductImportShort
{
    /// <summary>Quando este mesmo arquivo já foi aplicado antes, em outra importação.</summary>
    public DateTime? PreviouslyAppliedAt { get; set; }
    public List<ProductImportRow> Rows { get; set; } = [];
}
