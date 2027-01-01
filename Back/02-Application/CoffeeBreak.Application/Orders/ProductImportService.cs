using System.Security.Cryptography;
using System.Text.Json;
using CoffeeBreak.Application.Common;
using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Orders;

/// <summary>
/// Exportação e importação dos produtos de um fornecedor. Valem as permissões de /products: exportar exige
/// consultar; importar, cadastrar ou alterar (cada linha confere a sua). O fornecedor precisa estar ao alcance.
/// A importação nunca exclui.
/// </summary>
public class ProductImportService(
    IProductImportRepository repository, ICoffeeBreakAccess access, Authorizer authorizer, DataCache cache)
{
    public static readonly TimeSpan PreviewLifetime = TimeSpan.FromHours(24);

    public async Task<byte[]> Export(Guid supplierId, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Read, cancellationToken);
        await EnsureSupplier(permission, supplierId, cancellationToken);
        var products = await repository.Products(supplierId, cancellationToken);
        return ProductSheet.Export(products.Where(x => !x.IsDeleted));
    }

    /// <summary>Analisa o arquivo e guarda a prévia. Nenhum produto é alterado.</summary>
    public async Task<ProductImportResponse> Preview(Guid supplierId, string fileName, byte[] content, Guid userId,
        CancellationToken cancellationToken)
    {
        var permission = await RequireWrite(userId, cancellationToken);
        await EnsureSupplier(permission, supplierId, cancellationToken);

        var import = new ProductImport
        {
            Id = Guid.NewGuid(),
            SupplierId = supplierId,
            CreatedAt = DateTime.UtcNow,
            CreatedById = userId,
            FileName = fileName.Length > 200 ? fileName[^200..] : fileName,
            FileHash = Convert.ToHexString(SHA256.HashData(content)),
            Content = content
        };
        var (planned, previous, _) = await Analyze(import, permission, cancellationToken);
        Summarize(import, planned);

        await repository.DeletePending(DateTime.UtcNow - PreviewLifetime, cancellationToken);
        repository.Add(import);
        await repository.SaveChanges(cancellationToken);
        return Response(await Find(import.Id, cancellationToken), previous);
    }

    /// <summary>
    /// Aplica as linhas novas e alteradas, reanalisando o arquivo contra o banco atual. Confirmar de novo devolve o
    /// resultado já gravado.
    /// </summary>
    public async Task<ProductImportResponse> Confirm(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await RequireWrite(userId, cancellationToken);
        var import = await Find(id, cancellationToken);
        await EnsureSupplier(permission, import.SupplierId, cancellationToken);
        if (import.CreatedById != userId)
            throw new NotFoundException("Importação não encontrada.");
        if (import.AppliedAt != null)
            return Response(import);
        if (import.Content == null || import.CreatedAt < DateTime.UtcNow - PreviewLifetime)
            throw new BusinessException("A prévia expirou. Envie o arquivo novamente.");

        var (planned, previous, products) = await Analyze(import, permission, cancellationToken);
        var now = DateTime.UtcNow;
        foreach (var item in planned.Where(x => x.Values != null))
        {
            Product product;
            if (item.Row.Status == ProductImportStatus.New)
            {
                product = new Product
                {
                    Id = Guid.NewGuid(), SupplierId = import.SupplierId, CreatedAt = now, CreatedById = userId
                };
                repository.Add(product);
                item.Row.ProductId = product.Id;
            }
            else
            {
                product = products.Single(x => x.Id == item.Row.ProductId);
                product.UpdatedAt = now;
                product.UpdatedById = userId;
            }
            Apply(product, item.Values!);
        }

        Summarize(import, planned);
        import.AppliedAt = now;
        import.Content = null;
        // A versão da importação impede que duas confirmações simultâneas apliquem o arquivo duas vezes.
        await cache.Write(() => repository.SaveChanges(cancellationToken));
        return Response(import, previous);
    }

    public async Task<IReadOnlyList<ProductImportShort>> History(Guid supplierId, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Read, cancellationToken);
        await EnsureSupplier(permission, supplierId, cancellationToken);
        return (await repository.History(supplierId, cancellationToken)).Select(x => Fill(new ProductImportShort(), x)).ToList();
    }

    public async Task<ProductImportResponse> Get(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Read, cancellationToken);
        var import = await Find(id, cancellationToken);
        await EnsureSupplier(permission, import.SupplierId, cancellationToken);
        return Response(import);
    }

    /// <summary>O resultado por linha, em CSV.</summary>
    public async Task<byte[]> Report(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var import = await Get(id, userId, cancellationToken);
        string[] header = ["Linha", "Situação", "Chave", "Nome", "Mensagens", "Alterações"];
        return Csv.Write(new[] { header }.Concat(import.Rows.Select(x => new[]
        {
            x.Line.ToString(), StatusName(x.Status, import.AppliedAt != null), x.ProductId?.ToString() ?? string.Empty, x.Name,
            string.Join(" ", x.Messages), string.Join(" | ", x.Changes.Select(c => $"{c.Field}: {c.From} -> {c.To}"))
        })));
    }

    private static string StatusName(ProductImportStatus status, bool applied) => status switch
    {
        ProductImportStatus.New => applied ? "Cadastrado" : "Novo",
        ProductImportStatus.Update => applied ? "Atualizado" : "A atualizar",
        ProductImportStatus.Unchanged => "Sem alteração",
        ProductImportStatus.Duplicate => "Possível duplicidade",
        _ => "Inválido"
    };

    private async Task<(List<PlannedRow> Planned, DateTime? PreviouslyAppliedAt, List<Product> Products)> Analyze(
        ProductImport import, Permission permission, CancellationToken cancellationToken)
    {
        var userId = permission.Access.UserId;
        var applied = await repository.Applied(import.SupplierId, import.FileHash, cancellationToken);
        // Linhas sem chave que este mesmo arquivo já cadastrou: não são cadastradas de novo.
        var created = applied.SelectMany(x => Rows(x))
            .Where(x => x.Status == ProductImportStatus.New && x.ProductId != null)
            .GroupBy(x => x.Line)
            .ToDictionary(x => x.Key, x => x.Last().ProductId!.Value);

        var products = await repository.Products(import.SupplierId, cancellationToken);
        var context = new ProductSheetContext(
            products,
            await repository.Brands(cancellationToken),
            await repository.Categories(cancellationToken),
            created,
            permission.Access.ScopeFor(ResourceKeys.Products, SecurityActionIds.Create) != ScopeIds.None,
            permission.Access.ScopeFor(ResourceKeys.Products, SecurityActionIds.Update) != ScopeIds.None,
            await access.IsSupplierUser(userId, cancellationToken));

        return (ProductSheet.Analyze(import.Content!, context), applied.LastOrDefault()?.AppliedAt, products);
    }

    private static void Apply(Product product, ProductValues values)
    {
        product.Name = values.Name;
        product.BrandId = values.BrandId;
        product.CategoryId = values.CategoryId;
        product.UnitPrice = values.UnitPrice;
        product.UnitOfMeasure = values.UnitOfMeasure;
        product.QuantityPerPerson = values.QuantityPerPerson;
        product.Description = values.Description;
        product.IsActive = values.IsActive;
    }

    private static void Summarize(ProductImport import, List<PlannedRow> planned)
    {
        var rows = planned.Select(x => x.Row).ToList();
        int Count(ProductImportStatus status) => rows.Count(x => x.Status == status);
        import.NewCount = Count(ProductImportStatus.New);
        import.UpdatedCount = Count(ProductImportStatus.Update);
        import.UnchangedCount = Count(ProductImportStatus.Unchanged);
        import.InvalidCount = Count(ProductImportStatus.Invalid);
        import.DuplicateCount = Count(ProductImportStatus.Duplicate);
        import.Result = JsonSerializer.Serialize(rows);
    }

    private static List<ProductImportRow> Rows(ProductImport import)
        => JsonSerializer.Deserialize<List<ProductImportRow>>(import.Result) ?? [];

    private static T Fill<T>(T target, ProductImport import) where T : ProductImportShort
    {
        target.Id = import.Id;
        target.SupplierId = import.SupplierId;
        target.FileName = import.FileName;
        target.CreatedAt = import.CreatedAt;
        target.CreatedByName = import.CreatedBy?.FullName ?? string.Empty;
        target.AppliedAt = import.AppliedAt;
        target.NewCount = import.NewCount;
        target.UpdatedCount = import.UpdatedCount;
        target.UnchangedCount = import.UnchangedCount;
        target.InvalidCount = import.InvalidCount;
        target.DuplicateCount = import.DuplicateCount;
        return target;
    }

    private static ProductImportResponse Response(ProductImport import, DateTime? previouslyAppliedAt = null)
    {
        var response = Fill(new ProductImportResponse(), import);
        response.PreviouslyAppliedAt = previouslyAppliedAt;
        response.Rows = Rows(import);
        return response;
    }

    private async Task<ProductImport> Find(Guid id, CancellationToken cancellationToken)
        => await repository.Find(id, cancellationToken) ?? throw new NotFoundException("Importação não encontrada.");

    private async Task EnsureSupplier(Permission permission, Guid supplierId, CancellationToken cancellationToken)
    {
        if (!await access.SupplierInScope(permission.ToFilter(), supplierId, cancellationToken))
            throw new NotFoundException("Fornecedor não encontrado.");
    }

    private Task<Permission> Require(Guid userId, int action, CancellationToken cancellationToken)
        => authorizer.Require(userId, ResourceKeys.Products, action, cancellationToken);

    private async Task<Permission> RequireWrite(Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.List, cancellationToken);
        Authorizer.Ensure(permission.Access.ScopeFor(ResourceKeys.Products, SecurityActionIds.Create) != ScopeIds.None
            || permission.Access.ScopeFor(ResourceKeys.Products, SecurityActionIds.Update) != ScopeIds.None);
        return permission;
    }
}
