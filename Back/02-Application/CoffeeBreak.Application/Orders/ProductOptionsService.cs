using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Application.Orders;

/// <summary>
/// Listas de seleção da tela de produtos. Basta listar produtos: o fornecedor não tem privilégio nos cadastros
/// de fornecedores, marcas e categorias, e só recebe aqui o próprio fornecedor.
/// </summary>
public class ProductOptionsService(IProductsRepository products, Authorizer authorizer)
{
    public async Task<IReadOnlyList<OrderOption>> Suppliers(Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, cancellationToken);
        return await products.SupplierOptions(new ScopeFilter(userId, permission.Scope), cancellationToken);
    }

    public async Task<IReadOnlyList<OrderOption>> Brands(Guid userId, CancellationToken cancellationToken)
    {
        await Require(userId, cancellationToken);
        return await products.BrandOptions(cancellationToken);
    }

    public async Task<IReadOnlyList<OrderOption>> Categories(Guid userId, CancellationToken cancellationToken)
    {
        await Require(userId, cancellationToken);
        return await products.CategoryOptions(cancellationToken);
    }

    private Task<Permission> Require(Guid userId, CancellationToken cancellationToken)
        => authorizer.Require(userId, ResourceKeys.Products, SecurityActionIds.List, cancellationToken);
}
