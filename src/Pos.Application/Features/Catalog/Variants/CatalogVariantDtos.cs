using System.ComponentModel.DataAnnotations;

namespace Pos.Application.Features.Catalog.Variants;

public sealed class CatalogAttributeValueDto
{
    public Guid Id { get; set; }
    public string Value { get; set; } = string.Empty;
    public string? ColorHex { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
}

public sealed class CatalogAttributeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public IReadOnlyList<CatalogAttributeValueDto> Values { get; set; } = [];

    /// <summary>Category names using this attribute (for the list screen).</summary>
    public IReadOnlyList<string> ProductTypeNames { get; set; } = [];
}

public sealed class SaveCatalogAttributeValueDto
{
    /// <summary>Existing value id; null for a new value.</summary>
    public Guid? Id { get; set; }

    [Required]
    [MaxLength(80)]
    public string Value { get; set; } = string.Empty;

    [MaxLength(9)]
    public string? ColorHex { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class SaveCatalogAttributeDto
{
    [Required]
    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    /// <summary>Full ordered list. Values omitted are removed (or deactivated when in use).</summary>
    public List<SaveCatalogAttributeValueDto> Values { get; set; } = [];
}

public sealed class ProductTypeAttributeDto
{
    public Guid CatalogAttributeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsVariant { get; set; }
    public int SortOrder { get; set; }
    public IReadOnlyList<CatalogAttributeValueDto> Values { get; set; } = [];
}

public sealed class SetProductTypeAttributeDto
{
    public Guid CatalogAttributeId { get; set; }
    public bool IsVariant { get; set; }
}

public sealed class ProductModelListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public Guid ProductTypeId { get; set; }
    public string ProductTypeName { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public decimal TaxPercent { get; set; }
    public bool IsActive { get; set; }
    public int VariantCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int WithoutBarcodeCount { get; set; }
    public decimal TotalStock { get; set; }
}

public sealed class ProductVariantDto
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? VariantLabel { get; set; }
    public string? Barcode { get; set; }
    public string? Sku { get; set; }
    public bool UsesModelPrice { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal MinStockQuantity { get; set; }
    public bool IsActive { get; set; }

    /// <summary>Variant attribute id → value id.</summary>
    public Dictionary<Guid, Guid> ValueIds { get; set; } = [];
}

public sealed class ProductModelDetailDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Brand { get; set; }
    public string UnitOfMeasure { get; set; } = "und";
    public Guid ProductTypeId { get; set; }
    public string ProductTypeName { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public decimal TaxPercent { get; set; }
    public bool IsActive { get; set; }

    /// <summary>Category variant axes in order (rows, columns, filters).</summary>
    public IReadOnlyList<ProductTypeAttributeDto> VariantAttributes { get; set; } = [];
    public IReadOnlyList<ProductVariantDto> Variants { get; set; } = [];
}

public sealed class SaveProductModelDto
{
    [Required]
    public Guid ProductTypeId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(120)]
    public string? Brand { get; set; }

    [MaxLength(20)]
    public string? UnitOfMeasure { get; set; }

    [Range(0, double.MaxValue)]
    public decimal BasePrice { get; set; }

    [Range(0, 100)]
    public decimal TaxPercent { get; set; } = 19m;

    public bool IsActive { get; set; } = true;
}

public sealed class GenerateVariantsSelectionDto
{
    public Guid CatalogAttributeId { get; set; }
    public List<Guid> ValueIds { get; set; } = [];
}

public sealed class GenerateVariantsDto
{
    /// <summary>One entry per category variant attribute; every combination is created once.</summary>
    public List<GenerateVariantsSelectionDto> Selections { get; set; } = [];
}

public sealed class GenerateVariantsResultDto
{
    public int Created { get; set; }
    public int Skipped { get; set; }
    public ProductModelDetailDto Model { get; set; } = new();
}

public sealed class UpdateProductVariantDto
{
    [MaxLength(64)]
    public string? Barcode { get; set; }

    [MaxLength(64)]
    public string? Sku { get; set; }

    /// <summary>Null = follow the model base price.</summary>
    [Range(0, double.MaxValue)]
    public decimal? OwnPrice { get; set; }

    [Range(0, double.MaxValue)]
    public decimal StockQuantity { get; set; }

    [Range(0, double.MaxValue)]
    public decimal MinStockQuantity { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class ProductSpecificationDto
{
    public Guid CatalogAttributeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Value { get; set; }

    /// <summary>Configured values offered as suggestions (free text is still allowed).</summary>
    public IReadOnlyList<string> Suggestions { get; set; } = [];
}

public sealed class ProductSpecificationsDto
{
    public Guid ProductId { get; set; }
    public Guid? ProductModelId { get; set; }
    public string? ProductModelName { get; set; }
    public string? VariantLabel { get; set; }
    public IReadOnlyList<ProductSpecificationDto> Specifications { get; set; } = [];
}

public sealed class SetProductSpecificationDto
{
    public Guid CatalogAttributeId { get; set; }

    [MaxLength(200)]
    public string? Value { get; set; }
}
