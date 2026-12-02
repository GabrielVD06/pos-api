using Pos.Domain.Enums;

namespace Pos.Application.Features.Catalog;

public sealed class ProductListItemDto
{
    public Guid Id { get; set; }
    public EProductType CompositionType { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Barcode { get; set; }
    public string? Sku { get; set; }
    public string? Brand { get; set; }
    public string UnitOfMeasure { get; set; } = "und";
    public string? Size { get; set; }
    public string? Color { get; set; }
    public decimal MinStockQuantity { get; set; }
    /// <summary>IVA percent included in the unit price.</summary>
    public decimal TaxPercent { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal CostPrice { get; set; }
    public Guid ProductTypeId { get; set; }
    public string ProductTypeName { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; }
    public int? LunchTicketPackSize { get; set; }
    public bool IsLunchTicketRedeemable { get; set; }
    /// <summary>Finished-goods units when tenant uses ProductUnits stock mode.</summary>
    public decimal StockQuantity { get; set; }
    /// <summary>Set when this product is a variant of a model.</summary>
    public Guid? ProductModelId { get; set; }
    public string? VariantLabel { get; set; }
    public bool UsesModelPrice { get; set; }
}

public sealed class ProductMenuDto
{
    public IReadOnlyList<ProductListItemDto> Products { get; set; } = [];
}
