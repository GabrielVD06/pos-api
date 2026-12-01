using Pos.Domain.Common;

namespace Pos.Domain.Entities;

public class PurchaseLine : EntityBase, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid PurchaseId { get; set; }
    public Guid? IngredientId { get; set; }
    public Guid? ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }

    public Purchase Purchase { get; set; } = null!;
    public Ingredient? Ingredient { get; set; }
    public Product? Product { get; set; }
}
