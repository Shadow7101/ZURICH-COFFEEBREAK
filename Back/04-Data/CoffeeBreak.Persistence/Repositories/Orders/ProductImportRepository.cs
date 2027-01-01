using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Orders;

public class ProductImportRepository(AppDbContext context) : IProductImportRepository
{
    public Task<List<Product>> Products(Guid supplierId, CancellationToken cancellationToken)
        => context.Products.Include(x => x.Brand).Include(x => x.Category)
            .Where(x => x.SupplierId == supplierId)
            .OrderBy(x => x.Name).ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public Task<List<Brand>> Brands(CancellationToken cancellationToken)
        => context.Brands.Where(x => !x.IsDeleted).ToListAsync(cancellationToken);

    public Task<List<Category>> Categories(CancellationToken cancellationToken)
        => context.Categories.Where(x => !x.IsDeleted).ToListAsync(cancellationToken);

    public Task<List<ProductImport>> Applied(Guid supplierId, string fileHash, CancellationToken cancellationToken)
        => context.ProductImports.AsNoTracking()
            .Where(x => x.SupplierId == supplierId && x.FileHash == fileHash && x.AppliedAt != null)
            .OrderBy(x => x.AppliedAt)
            .ToListAsync(cancellationToken);

    public Task<ProductImport?> Find(Guid id, CancellationToken cancellationToken)
        => context.ProductImports.Include(x => x.CreatedBy).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<List<ProductImport>> History(Guid supplierId, CancellationToken cancellationToken)
        => context.ProductImports.AsNoTracking()
            .Where(x => x.SupplierId == supplierId && x.AppliedAt != null)
            .OrderByDescending(x => x.AppliedAt)
            .Take(50)
            .Select(x => new ProductImport
            {
                Id = x.Id,
                SupplierId = x.SupplierId,
                FileName = x.FileName,
                CreatedAt = x.CreatedAt,
                AppliedAt = x.AppliedAt,
                NewCount = x.NewCount,
                UpdatedCount = x.UpdatedCount,
                UnchangedCount = x.UnchangedCount,
                InvalidCount = x.InvalidCount,
                DuplicateCount = x.DuplicateCount,
                CreatedBy = x.CreatedBy
            })
            .ToListAsync(cancellationToken);

    public Task DeletePending(DateTime createdBefore, CancellationToken cancellationToken)
        => context.ProductImports.Where(x => x.AppliedAt == null && x.CreatedAt < createdBefore)
            .ExecuteDeleteAsync(cancellationToken);

    public void Add(Product product) => context.Products.Add(product);

    public void Add(ProductImport import) => context.ProductImports.Add(import);

    public Task SaveChanges(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
