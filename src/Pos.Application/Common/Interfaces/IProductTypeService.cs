using Pos.Application.Common.Models;
using Pos.Application.Features.Catalog.ProductTypes;

namespace Pos.Application.Common.Interfaces;

public interface IProductTypeService
{
    Task<PagedResult<ProductTypeDto>> ListAsync(ListQuery query, CancellationToken cancellationToken = default);
    Task<ProductTypeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductTypeDto> CreateAsync(CreateProductTypeDto dto, CancellationToken cancellationToken = default);
    Task<ProductTypeDto?> UpdateAsync(Guid id, UpdateProductTypeDto dto, CancellationToken cancellationToken = default);
    Task<bool> SoftDeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
