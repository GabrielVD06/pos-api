using Pos.Domain.Common;

namespace Pos.Domain.Entities;

/// <summary>
/// Store-defined product attribute (Color, Talla, Medida, Material, Voltaje…).
/// Categories decide whether it splits variants or is only a specification.
/// </summary>
public class CatalogAttribute : EntityBase, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<CatalogAttributeValue> Values { get; set; } = new List<CatalogAttributeValue>();
}

/// <summary>Fixed list value for a <see cref="CatalogAttribute"/> (Azul, M, 1/4" x 1"…).</summary>
public class CatalogAttributeValue : EntityBase, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CatalogAttributeId { get; set; }
    public string Value { get; set; } = string.Empty;
    public int SortOrder { get; set; }

    /// <summary>Optional swatch (#RRGGBB) for color-like attributes.</summary>
    public string? ColorHex { get; set; }

    public bool IsActive { get; set; } = true;

    public CatalogAttribute CatalogAttribute { get; set; } = null!;
}

/// <summary>Attribute assigned to a category, as variant axis or as specification.</summary>
public class ProductTypeAttribute : EntityBase, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProductTypeId { get; set; }
    public Guid CatalogAttributeId { get; set; }

    /// <summary>True: creates sellable variants with own stock. False: descriptive specification.</summary>
    public bool IsVariant { get; set; }

    /// <summary>Among variant attributes: 0 = matrix rows, 1 = columns, 2+ = filters.</summary>
    public int SortOrder { get; set; }

    public ProductType ProductType { get; set; } = null!;
    public CatalogAttribute CatalogAttribute { get; set; } = null!;
}

/// <summary>Value of an attribute on a concrete product (variant axis value or specification text).</summary>
public class ProductAttributeValue : EntityBase, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProductId { get; set; }
    public Guid CatalogAttributeId { get; set; }
    public Guid? CatalogAttributeValueId { get; set; }
    public string? TextValue { get; set; }

    public Product Product { get; set; } = null!;
    public CatalogAttribute CatalogAttribute { get; set; } = null!;
    public CatalogAttributeValue? CatalogAttributeValue { get; set; }
}
