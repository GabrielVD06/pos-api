using Pos.Application.Features.Catalog.Variants;

namespace Pos.Application.Common.Interfaces;

public interface ICatalogVariantService
{
    Task<IReadOnlyList<CatalogAttributeDto>> ListAttributesAsync(bool includeInactive, CancellationToken cancellationToken = default);
    Task<CatalogAttributeDto> CreateAttributeAsync(SaveCatalogAttributeDto dto, CancellationToken cancellationToken = default);
    Task<CatalogAttributeDto?> UpdateAttributeAsync(Guid id, SaveCatalogAttributeDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeactivateAttributeAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductTypeAttributeDto>> GetProductTypeAttributesAsync(Guid productTypeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductTypeAttributeDto>?> SetProductTypeAttributesAsync(
        Guid productTypeId,
        IReadOnlyList<SetProductTypeAttributeDto> items,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductModelListItemDto>> ListModelsAsync(
        string? search,
        Guid? productTypeId,
        bool includeInactive,
        CancellationToken cancellationToken = default);
    Task<ProductModelDetailDto?> GetModelAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductModelDetailDto> CreateModelAsync(SaveProductModelDto dto, CancellationToken cancellationToken = default);
    Task<ProductModelDetailDto?> UpdateModelAsync(Guid id, SaveProductModelDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeactivateModelAsync(Guid id, CancellationToken cancellationToken = default);
    Task<GenerateVariantsResultDto?> GenerateVariantsAsync(Guid modelId, GenerateVariantsDto dto, CancellationToken cancellationToken = default);
    Task<ProductVariantDto?> UpdateVariantAsync(
        Guid modelId,
        Guid productId,
        UpdateProductVariantDto dto,
        CancellationToken cancellationToken = default);

    Task<ProductSpecificationsDto?> GetSpecificationsAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<ProductSpecificationsDto?> SetSpecificationsAsync(
        Guid productId,
        IReadOnlyList<SetProductSpecificationDto> items,
        CancellationToken cancellationToken = default);
}
