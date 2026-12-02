using Pos.Domain.Common;

namespace Pos.Domain.Entities;

/// <summary>
/// Groups sellable variants (each one a <see cref="Product"/> with its own code and stock),
/// e.g. "Camisa Oxford" → Azul / M, Azul / L…
/// </summary>
public class ProductModel : EntityBase, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProductTypeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Brand { get; set; }
    public string UnitOfMeasure { get; set; } = "und";

    /// <summary>Price for variants that do not set their own.</summary>
    public decimal BasePrice { get; set; }

    public decimal TaxPercent { get; set; } = 19m;
    public bool IsActive { get; set; } = true;

    public ProductType ProductType { get; set; } = null!;
    public ICollection<Product> Variants { get; set; } = new List<Product>();
}
