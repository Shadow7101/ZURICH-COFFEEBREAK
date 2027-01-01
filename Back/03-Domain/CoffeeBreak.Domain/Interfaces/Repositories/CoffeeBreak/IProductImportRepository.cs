using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

namespace CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;

public interface IProductImportRepository
{
    /// <summary>Todos os produtos do fornecedor, também os excluídos, com marca e categoria, para alterar.</summary>
    Task<List<Product>> Products(Guid supplierId, CancellationToken cancellationToken);
    /// <summary>Não excluídas, ativas ou não.</summary>
    Task<List<Brand>> Brands(CancellationToken cancellationToken);
    Task<List<Category>> Categories(CancellationToken cancellationToken);

    /// <summary>As importações já aplicadas deste arquivo para o fornecedor, da mais antiga para a mais nova.</summary>
    Task<List<ProductImport>> Applied(Guid supplierId, string fileHash, CancellationToken cancellationToken);
    Task<ProductImport?> Find(Guid id, CancellationToken cancellationToken);
    /// <summary>As aplicadas, da mais nova para a mais antiga (até 50), com o autor e sem o resultado por linha.</summary>
    Task<List<ProductImport>> History(Guid supplierId, CancellationToken cancellationToken);
    Task DeletePending(DateTime createdBefore, CancellationToken cancellationToken);

    void Add(Product product);
    void Add(ProductImport import);
    /// <summary>Uma transação só: produtos e importação são gravados juntos ou nada é gravado.</summary>
    Task SaveChanges(CancellationToken cancellationToken);
}
