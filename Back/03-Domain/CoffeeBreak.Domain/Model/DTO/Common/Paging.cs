using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace CoffeeBreak.Domain.Model.DTO.Common;

/// <summary>Parâmetros de listagem que o cliente pode informar.</summary>
public class PageRequest
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    [Range(1, 1_000_000)]
    public int Page { get; set; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; set; } = DefaultPageSize;

    [StringLength(100)]
    public string? Search { get; set; }

    /// <summary>Campo da listagem pelo qual ordenar. Vazio ou desconhecido mantém a ordem padrão.</summary>
    [StringLength(50)]
    public string? Sort { get; set; }

    public bool Descending { get; set; }
}

/// <summary>Até onde a consulta alcança. Só a autorização monta este filtro; nunca vem do cliente.</summary>
public record ScopeFilter(Guid UserId, int Scope);

/// <summary>Filtros de fornecedores, locais, produtos e vínculos.</summary>
public record CatalogFilter(Guid? SupplierId = null, Guid? CategoryId = null, Guid? BrandId = null, Guid? UnitId = null);

/// <summary>Listagem a executar: página, busca e o alcance definido pela autorização.</summary>
public record ListQuery(int Page = 1, int PageSize = PageRequest.DefaultPageSize, string? Search = null)
{
    public ScopeFilter? Scope { get; init; }

    /// <summary>Restringe a lista ao perfil, unidade ou equipe (vínculos), ou ao módulo (recursos).</summary>
    public Guid? LinkedId { get; init; }

    /// <summary>Restringe a lista a um registro de chave inteira (o país dos estados).</summary>
    public int? LinkedCode { get; init; }

    /// <summary>Filtros próprios das listagens do Coffee Break.</summary>
    public CatalogFilter? Filter { get; init; }

    /// <summary>Restringe os perfis aos que têm alguma destas tags.</summary>
    public IReadOnlyList<Guid>? RoleTagIds { get; init; }

    public string? Sort { get; init; }
    public bool Descending { get; init; }

    /// <summary>Nome da propriedade do item pedida em <see cref="Sort"/>, ou nulo se o item não a tiver.</summary>
    public string? SortProperty<T>()
        => string.IsNullOrWhiteSpace(Sort)
            ? null
            : typeof(T).GetProperty(Sort, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)?.Name;

    public string? Term => string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();

    /// <summary>Sem alcance definido nada é listado: protege contra uma cadeia montada sem autorização.</summary>
    public ScopeFilter RequireScope()
        => Scope ?? throw new InvalidOperationException("Listagem sem filtro de escopo.");
}

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => PageSize > 0 ? (TotalCount + PageSize - 1) / PageSize : 0;
}
