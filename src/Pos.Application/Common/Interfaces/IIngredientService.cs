using Pos.Application.Common.Models;
using Pos.Application.Features.Catalog.Ingredients;

namespace Pos.Application.Common.Interfaces;

public interface IIngredientService
{
    Task<PagedResult<IngredientDto>> ListAsync(ListQuery query, CancellationToken cancellationToken = default);

    Task<IngredientDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IngredientDto> CreateAsync(CreateIngredientDto dto, CancellationToken cancellationToken = default);

    Task<IngredientDto?> UpdateAsync(Guid id, UpdateIngredientDto dto, CancellationToken cancellationToken = default);

    Task<bool> SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
