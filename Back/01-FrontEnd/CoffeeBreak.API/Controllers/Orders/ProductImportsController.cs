using CoffeeBreak.API.Security;
using CoffeeBreak.Application.Orders;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.More;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeBreak.API.Controllers.Orders;

/// <summary>Exportação e importação dos produtos de um fornecedor em CSV.</summary>
[ApiController]
[Authorize(Policies.PasswordChanged)]
[Route("api/products")]
public class ProductImportsController(ProductImportService imports) : ControllerBase
{
    private const string CsvType = "text/csv; charset=utf-8";

    [HttpGet("export")]
    public async Task<FileContentResult> Export([FromQuery] Guid supplierId, CancellationToken cancellationToken)
        => File(await imports.Export(supplierId, User.GetUserId(), cancellationToken), CsvType, "produtos.csv");

    /// <summary>Formulário multipart com os campos <c>supplierId</c> e <c>file</c>. Devolve a prévia.</summary>
    [HttpPost("imports")]
    [RequestSizeLimit(Csv.MaxBytes + 64 * 1024)]
    public async Task<ProductImportResponse> Preview([FromForm] Guid supplierId, IFormFile file, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        await file.CopyToAsync(content, cancellationToken);
        return await imports.Preview(supplierId, Path.GetFileName(file.FileName), content.ToArray(), User.GetUserId(), cancellationToken);
    }

    [HttpPost("imports/{id:guid}/confirm")]
    public Task<ProductImportResponse> Confirm(Guid id, CancellationToken cancellationToken)
        => imports.Confirm(id, User.GetUserId(), cancellationToken);

    [HttpGet("imports")]
    public Task<IReadOnlyList<ProductImportShort>> History([FromQuery] Guid supplierId, CancellationToken cancellationToken)
        => imports.History(supplierId, User.GetUserId(), cancellationToken);

    [HttpGet("imports/{id:guid}")]
    public Task<ProductImportResponse> Get(Guid id, CancellationToken cancellationToken)
        => imports.Get(id, User.GetUserId(), cancellationToken);

    [HttpGet("imports/{id:guid}/report")]
    public async Task<FileContentResult> Report(Guid id, CancellationToken cancellationToken)
        => File(await imports.Report(id, User.GetUserId(), cancellationToken), CsvType, "importacao.csv");
}
