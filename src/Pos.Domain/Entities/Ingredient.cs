using Pos.Domain.Common;
using Pos.Domain.Enums;

namespace Pos.Domain.Entities;

public class Ingredient : EntityBase, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid IngredientCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public IngredientUnit Unit { get; set; }
    public decimal? UnitCost { get; set; }
    public decimal? StockQuantity { get; set; }
    public decimal? ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;

    public IngredientCategory IngredientCategory { get; set; } = null!;
    public ICollection<ProductIngredient> ProductIngredients { get; set; } = new List<ProductIngredient>();
}
