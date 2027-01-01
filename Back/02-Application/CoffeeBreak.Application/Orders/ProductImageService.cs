using CoffeeBreak.Application.Common;
using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Orders;

/// <summary>
/// A imagem segue as permissões do produto: ver exige consultar, enviar e remover exigem alterar, sempre com o
/// produto ao alcance.
/// </summary>
public class ProductImageService(
    IProductsRepository products, ICoffeeBreakAccess access, Authorizer authorizer, DataCache cache)
{
    public async Task<ProductImageContent> Get(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Read, cancellationToken);
        if (!await access.ProductInScope(permission.ToFilter(), id, cancellationToken))
            throw NotFound();
        return await products.GetImage(id, cancellationToken) ?? throw NotFound();
    }

    public async Task Set(Guid id, byte[] content, Guid userId, CancellationToken cancellationToken)
    {
        await EnsureEditable(id, userId, cancellationToken);
        if (content.Length > ImageRules.MaxBytes)
            throw new BusinessException("A imagem deve ter no máximo 2 MB.");
        var contentType = ImageRules.ContentType(content)
            ?? throw new BusinessException("Envie uma imagem JPEG, PNG ou WebP.");
        await cache.Write(() => products.SetImage(id, content, contentType, userId, cancellationToken));
    }

    public async Task Remove(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await EnsureEditable(id, userId, cancellationToken);
        await cache.Write(() => products.RemoveImage(id, cancellationToken));
    }

    private async Task EnsureEditable(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Update, cancellationToken);
        permission.EnsureReachable(await access.ProductInScope(permission.ToFilter(), id, cancellationToken));
    }

    private Task<Permission> Require(Guid userId, int action, CancellationToken cancellationToken)
        => authorizer.Require(userId, ResourceKeys.Products, action, cancellationToken);

    private static NotFoundException NotFound() => new("Imagem não encontrada.");
}
