using Pos.Application.Common.Models;
using Pos.Application.Features.Catalog.IngredientCategories;

namespace Pos.Application.Common.Interfaces;

public interface IIngredientCategoryService
{
    Task<PagedResult<IngredientCategoryDto>> ListAsync(ListQuery query, CancellationToken cancellationToken = default);
    Task<IngredientCategoryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IngredientCategoryDto> CreateAsync(CreateIngredientCategoryDto dto, CancellationToken cancellationToken = default);
    Task<IngredientCategoryDto?> UpdateAsync(Guid id, UpdateIngredientCategoryDto dto, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
