using Microsoft.AspNetCore.Mvc;
using Pos.Api.Authorization;
using Pos.Application.Authorization;
using Pos.Application.Common.Interfaces;
using Pos.Application.Features.Catalog.Variants;

namespace Pos.Api.Controllers;

[ApiController]
[Route("api/catalog-attributes")]
public sealed class CatalogAttributesController : ControllerBase
{
    private readonly ICatalogVariantService _service;

    public CatalogAttributesController(ICatalogVariantService service) => _service = service;

    [HttpGet]
    [RequireFeature(FeatureCodes.CatalogProducts)]
    public async Task<ActionResult<IReadOnlyList<CatalogAttributeDto>>> List(
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default) =>
        Ok(await _service.ListAttributesAsync(includeInactive, cancellationToken));

    [HttpPost]
    [RequireFeature(FeatureCodes.CatalogProductTypes)]
    public async Task<ActionResult<CatalogAttributeDto>> Create(
        [FromBody] SaveCatalogAttributeDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);
        try
        {
            return Ok(await _service.CreateAttributeAsync(dto, cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [RequireFeature(FeatureCodes.CatalogProductTypes)]
    public async Task<ActionResult<CatalogAttributeDto>> Update(
        Guid id,
        [FromBody] SaveCatalogAttributeDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);
        try
        {
            var updated = await _service.UpdateAttributeAsync(id, dto, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    [RequireFeature(FeatureCodes.CatalogProductTypes)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken = default) =>
        await _service.DeactivateAttributeAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpGet("product-types/{productTypeId:guid}")]
    [RequireFeature(FeatureCodes.CatalogProducts)]
    public async Task<ActionResult<IReadOnlyList<ProductTypeAttributeDto>>> GetForProductType(
        Guid productTypeId,
        CancellationToken cancellationToken = default) =>
        Ok(await _service.GetProductTypeAttributesAsync(productTypeId, cancellationToken));

    [HttpPut("product-types/{productTypeId:guid}")]
    [RequireFeature(FeatureCodes.CatalogProductTypes)]
    public async Task<ActionResult<IReadOnlyList<ProductTypeAttributeDto>>> SetForProductType(
        Guid productTypeId,
        [FromBody] List<SetProductTypeAttributeDto> items,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _service.SetProductTypeAttributesAsync(productTypeId, items, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
