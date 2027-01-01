namespace CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

/// <summary>
/// A imagem do produto, fora da tabela de produtos: as listagens não carregam os bytes e a troca da imagem
/// não muda a versão do produto que está em edição.
/// </summary>
public class ProductImage
{
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public byte[] Content { get; set; } = [];
    public string ContentType { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
    public Guid UpdatedById { get; set; }
}
