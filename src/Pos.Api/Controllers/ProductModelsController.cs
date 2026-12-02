using Microsoft.AspNetCore.Mvc;
using Pos.Api.Authorization;
using Pos.Application.Authorization;
using Pos.Application.Common.Interfaces;
using Pos.Application.Features.Catalog.Variants;

namespace Pos.Api.Controllers;

[ApiController]
[Route("api/product-models")]
[RequireFeature(FeatureCodes.CatalogProducts)]
public sealed class ProductModelsController : ControllerBase
{
    private readonly ICatalogVariantService _service;

    public ProductModelsController(ICatalogVariantService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductModelListItemDto>>> List(
        [FromQuery] string? search,
        [FromQuery] Guid? productTypeId,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default) =>
        Ok(await _service.ListModelsAsync(search, productTypeId, includeInactive, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductModelDetailDto>> Get(Guid id, CancellationToken cancellationToken = default)
    {
        var model = await _service.GetModelAsync(id, cancellationToken);
        return model is null ? NotFound() : Ok(model);
    }

    [HttpPost]
    public Task<ActionResult<ProductModelDetailDto>> Create(
        [FromBody] SaveProductModelDto dto,
        CancellationToken cancellationToken = default) =>
        Run<ProductModelDetailDto>(async () => Ok(await _service.CreateModelAsync(dto, cancellationToken)));

    [HttpPut("{id:guid}")]
    public Task<ActionResult<ProductModelDetailDto>> Update(
        Guid id,
        [FromBody] SaveProductModelDto dto,
        CancellationToken cancellationToken = default) =>
        Run<ProductModelDetailDto>(async () =>
        {
            var updated = await _service.UpdateModelAsync(id, dto, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        });

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken = default) =>
        await _service.DeactivateModelAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpPost("{id:guid}/variants/generate")]
    public Task<ActionResult<GenerateVariantsResultDto>> Generate(
        Guid id,
        [FromBody] GenerateVariantsDto dto,
        CancellationToken cancellationToken = default) =>
        Run<GenerateVariantsResultDto>(async () =>
        {
            var result = await _service.GenerateVariantsAsync(id, dto, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        });

    [HttpPut("{id:guid}/variants/{productId:guid}")]
    public Task<ActionResult<ProductVariantDto>> UpdateVariant(
        Guid id,
        Guid productId,
        [FromBody] UpdateProductVariantDto dto,
        CancellationToken cancellationToken = default) =>
        Run<ProductVariantDto>(async () =>
        {
            var result = await _service.UpdateVariantAsync(id, productId, dto, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        });

    [HttpGet("~/api/product-specifications/{productId:guid}")]
    public async Task<ActionResult<ProductSpecificationsDto>> GetSpecifications(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetSpecificationsAsync(productId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("~/api/product-specifications/{productId:guid}")]
    public async Task<ActionResult<ProductSpecificationsDto>> SetSpecifications(
        Guid productId,
        [FromBody] List<SetProductSpecificationDto> items,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.SetSpecificationsAsync(productId, items, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    private async Task<ActionResult<T>> Run<T>(Func<Task<ActionResult<T>>> action)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);
        try
        {
            return await action();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
