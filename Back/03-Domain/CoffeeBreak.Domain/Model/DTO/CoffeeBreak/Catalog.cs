using System.ComponentModel.DataAnnotations;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

namespace CoffeeBreak.Domain.Model.DTO.CoffeeBreak;

public abstract class AuditedResponse
{
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }
    public byte[] Version { get; set; } = [];
}

// ---------- Marcas e categorias ----------

public abstract class CatalogRequest
{
    [Required, StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    [StringLength(255)]
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Obrigatória na alteração.</summary>
    public byte[]? Version { get; set; }
}

public abstract class CatalogResponse : AuditedResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public abstract class CatalogShort
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public class BrandRequest : CatalogRequest;
public class BrandResponse : CatalogResponse;
public class BrandShort : CatalogShort;
public class CategoryRequest : CatalogRequest;
public class CategoryResponse : CatalogResponse;
public class CategoryShort : CatalogShort;

// ---------- Fornecedores ----------

public class SupplierRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    [Required, StringLength(200, MinimumLength = 2)]
    public string LegalName { get; set; } = string.Empty;
    /// <summary>Com ou sem pontuação.</summary>
    [Required, StringLength(20)]
    public string Cnpj { get; set; } = string.Empty;
    [StringLength(20)]
    public string? Phone { get; set; }
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;
    [StringLength(2000)]
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public byte[]? Version { get; set; }
}

public class SupplierResponse : AuditedResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string LegalName { get; set; } = string.Empty;
    public string Cnpj { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public class SupplierShort
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Cnpj { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public record SupplierUnitKey(Guid SupplierId, Guid UnitId);

public class SupplierUnitRequest
{
    [Required]
    public Guid SupplierId { get; set; }
    [Required]
    public Guid UnitId { get; set; }
}

public class SupplierUnitResponse
{
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public Guid UnitId { get; set; }
    public string UnitName { get; set; } = string.Empty;
}

public class SupplierUnitShort : SupplierUnitResponse;

public record SupplierUserKey(Guid SupplierId, Guid UserId);

public class SupplierUserRequest
{
    [Required]
    public Guid SupplierId { get; set; }
    [Required]
    public Guid UserId { get; set; }
}

public class SupplierUserResponse
{
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class SupplierUserShort : SupplierUserResponse;

public class SupplierUserCandidate
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

// ---------- Locais de evento ----------

public class EventLocationRequest
{
    [Required]
    public Guid? UnitId { get; set; }
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    [Required, StringLength(200)]
    public string Location { get; set; } = string.Empty;
    [Required, StringLength(20)]
    public string Number { get; set; } = string.Empty;
    [StringLength(200)]
    public string? Complement { get; set; }
    [Required, StringLength(80)]
    public string City { get; set; } = string.Empty;
    [Required]
    public int? StateId { get; set; }
    [Range(1, 100_000)]
    public int MaxPeople { get; set; }
    public bool IsActive { get; set; } = true;
    public byte[]? Version { get; set; }
}

public class EventLocationResponse : AuditedResponse
{
    public Guid Id { get; set; }
    public Guid UnitId { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string? Complement { get; set; }
    public string City { get; set; } = string.Empty;
    public int StateId { get; set; }
    public string StateCode { get; set; } = string.Empty;
    public int CountryId { get; set; }
    public int MaxPeople { get; set; }
    public bool IsActive { get; set; }
}

public class EventLocationShort
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string StateCode { get; set; } = string.Empty;
    public int MaxPeople { get; set; }
    public bool IsActive { get; set; }
}

// ---------- Produtos ----------

public class ProductRequest
{
    [Required]
    public Guid? SupplierId { get; set; }
    [Required]
    public Guid? BrandId { get; set; }
    [Required]
    public Guid? CategoryId { get; set; }
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    [StringLength(2000)]
    public string? Description { get; set; }
    [Range(0, 9_999_999.99)]
    public decimal UnitPrice { get; set; }
    /// <summary>Ignorado quando quem grava é o fornecedor.</summary>
    [Range(1, 1000)]
    public int QuantityPerPerson { get; set; } = 1;
    [EnumDataType(typeof(UnitOfMeasure))]
    public UnitOfMeasure UnitOfMeasure { get; set; } = UnitOfMeasure.Unit;
    public bool IsActive { get; set; } = true;
    public byte[]? Version { get; set; }
}

public class ProductResponse : AuditedResponse
{
    public Guid Id { get; set; }
    /// <summary>Nulo sem imagem; muda a cada troca.</summary>
    public DateTime? ImageVersion { get; set; }
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public Guid BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal UnitPrice { get; set; }
    public int QuantityPerPerson { get; set; }
    public UnitOfMeasure UnitOfMeasure { get; set; }
    public bool IsActive { get; set; }
}

public class ProductShort
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int QuantityPerPerson { get; set; }
    public bool HasImage { get; set; }
    public bool IsActive { get; set; }
}
