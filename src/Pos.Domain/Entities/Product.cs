using Pos.Domain.Common;
using Pos.Domain.Enums;

namespace Pos.Domain.Entities;

public class Product : EntityBase, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProductTypeId { get; set; }
    public EProductType CompositionType { get; set; } = EProductType.Resale;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>
    /// Optional product barcode / sticker code (unique per tenant when set).
    /// Used for sales and production scan entry.
    /// </summary>
    public string? Barcode { get; set; }

    /// <summary>Store SKU, unique per tenant when set.</summary>
    public string? Sku { get; set; }

    public string? Brand { get; set; }

    /// <summary>Sell unit: und, par, m, kg, etc.</summary>
    public string UnitOfMeasure { get; set; } = "und";

    public string? Size { get; set; }

    public string? Color { get; set; }

    /// <summary>Alert level for finished-goods stock. Zero means no alert.</summary>
    public decimal MinStockQuantity { get; set; }

    /// <summary>IVA percent included in <see cref="UnitPrice"/> (19, 5, or 0).</summary>
    public decimal TaxPercent { get; set; } = 19m;

    public string? ImagePath { get; set; }
    public decimal UnitPrice { get; set; }
    /// <summary>Used as product cost when tenant inventory is off. Ignored for COGS while inventory is on.</summary>
    public decimal ManualCostPrice { get; set; }

    /// <summary>
    /// Finished-goods units available when <see cref="Enums.StockControlMode.ProductUnits"/> is on.
    /// Increased by production documents; decreased on sale.
    /// </summary>
    public decimal StockQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// When set (e.g. 10 or 20), selling this product creates a prepaid lunch-ticket booklet.
    /// Null means the product is not a tiquetera pack.
    /// </summary>
    public int? LunchTicketPackSize { get; set; }

    /// <summary>
    /// When true, this product may be paid only with payment method Tiquetera (typically Almuerzo).
    /// </summary>
    public bool IsLunchTicketRedeemable { get; set; }

    /// <summary>Set when this product is a variant of a model (color/talla, medida/material…).</summary>
    public Guid? ProductModelId { get; set; }

    /// <summary>Variant only: true while the price follows <see cref="ProductModel.BasePrice"/>.</summary>
    public bool UsesModelPrice { get; set; }

    /// <summary>Variant only: e.g. "Azul / M".</summary>
    public string? VariantLabel { get; set; }

    public ProductType ProductType { get; set; } = null!;
    public ProductModel? ProductModel { get; set; }
    public ICollection<ProductAttributeValue> AttributeValues { get; set; } = new List<ProductAttributeValue>();
    public ICollection<ProductIngredient> ProductIngredients { get; set; } = new List<ProductIngredient>();
    public ICollection<ProductBundleLine> BundleComponents { get; set; } = new List<ProductBundleLine>();
    public ICollection<SalesOrderLine> SalesOrderLines { get; set; } = new List<SalesOrderLine>();
}
