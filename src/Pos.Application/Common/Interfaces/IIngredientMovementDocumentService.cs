using Pos.Application.Common.Models;
using Pos.Application.Features.Inventory.IngredientMovements;

namespace Pos.Application.Common.Interfaces;

public interface IIngredientMovementDocumentService
{
    Task<PagedResult<IngredientMovementDocumentListItemDto>> ListAsync(ListQuery query, CancellationToken cancellationToken = default);
    Task<IngredientMovementDocumentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IngredientMovementDocumentDto> CreateAsync(CreateIngredientMovementDocumentDto dto, CancellationToken cancellationToken = default);
}
