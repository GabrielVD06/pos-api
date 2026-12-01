using System.ComponentModel.DataAnnotations;
using Pos.Domain.Enums;

namespace Pos.Application.Features.Catalog.Products;

public sealed class CreateProductDto
{
    public EProductType CompositionType { get; set; } = EProductType.Resale;

    [Required]
    public Guid ProductTypeId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    [MaxLength(64)]
    public string? Barcode { get; set; }

    [MaxLength(64)]
    public string? Sku { get; set; }

    [MaxLength(120)]
    public string? Brand { get; set; }

    [MaxLength(20)]
    public string? UnitOfMeasure { get; set; }

    [MaxLength(40)]
    public string? Size { get; set; }

    [MaxLength(40)]
    public string? Color { get; set; }

    [Range(0, double.MaxValue)]
    public decimal MinStockQuantity { get; set; }

    [Range(0, 100)]
    public decimal TaxPercent { get; set; } = 19m;

    [Range(0, double.MaxValue)]
    public decimal? StockQuantity { get; set; }

    [Range(0, double.MaxValue)]
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Optional cost when inventory is disabled. Ignored (must be null or 0) while inventory is enabled.
    /// For combos this is the combo's own cost, not a sum of components.
    /// </summary>
    [Range(0, double.MaxValue)]
    public decimal? CostPrice { get; set; }

    /// <summary>Required when <see cref="CompositionType"/> is <see cref="EProductType.Resale"/>.</summary>
    public Guid? ResaleIngredientId { get; set; }

    [Range(0.0001, double.MaxValue)]
    public decimal ResaleQuantity { get; set; } = 1m;

    /// <summary>Required when <see cref="CompositionType"/> is <see cref="EProductType.Bundle"/>.</summary>
    public List<SetProductBundleLineDto>? BundleLines { get; set; }
}

public sealed class UpdateProductDto
{
    public EProductType CompositionType { get; set; } = EProductType.Resale;

    [Required]
    public Guid ProductTypeId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    [MaxLength(64)]
    public string? Barcode { get; set; }

    [MaxLength(64)]
    public string? Sku { get; set; }

    [MaxLength(120)]
    public string? Brand { get; set; }

    [MaxLength(20)]
    public string? UnitOfMeasure { get; set; }

    [MaxLength(40)]
    public string? Size { get; set; }

    [MaxLength(40)]
    public string? Color { get; set; }

    [Range(0, double.MaxValue)]
    public decimal MinStockQuantity { get; set; }

    [Range(0, 100)]
    public decimal TaxPercent { get; set; } = 19m;

    [Range(0, double.MaxValue)]
    public decimal? StockQuantity { get; set; }

    [Range(0, double.MaxValue)]
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Optional cost when inventory is disabled. Ignored (must be null or 0) while inventory is enabled.
    /// For combos this is the combo's own cost, not a sum of components.
    /// </summary>
    [Range(0, double.MaxValue)]
    public decimal? CostPrice { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Required when <see cref="CompositionType"/> is <see cref="EProductType.Resale"/>.</summary>
    public Guid? ResaleIngredientId { get; set; }

    [Range(0.0001, double.MaxValue)]
    public decimal ResaleQuantity { get; set; } = 1m;

    /// <summary>Required when <see cref="CompositionType"/> is <see cref="EProductType.Bundle"/>.</summary>
    public List<SetProductBundleLineDto>? BundleLines { get; set; }
}
