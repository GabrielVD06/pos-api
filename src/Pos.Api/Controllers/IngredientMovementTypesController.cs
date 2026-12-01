using Microsoft.AspNetCore.Mvc;
using Pos.Api.Authorization;
using Pos.Application.Authorization;
using Pos.Application.Common.Interfaces;
using Pos.Application.Common.Models;
using Pos.Application.Features.Inventory.IngredientMovementTypes;

namespace Pos.Api.Controllers;

[ApiController]
[RequireFeature(FeatureCodes.InventoryIngredientMovementTypes)]
[Route("api/[controller]")]
public sealed class IngredientMovementTypesController : ControllerBase
{
    private readonly IIngredientMovementTypeService _service;

    public IngredientMovementTypesController(IIngredientMovementTypeService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResult<IngredientMovementTypeDto>>> List(
        [FromQuery] ListQuery query,
        CancellationToken cancellationToken = default) =>
        Ok(await _service.ListAsync(query, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<IngredientMovementTypeDto>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await _service.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<IngredientMovementTypeDto>> Create(
        [FromBody] CreateIngredientMovementTypeDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);
        try
        {
            var created = await _service.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<IngredientMovementTypeDto>> Update(
        Guid id,
        [FromBody] UpdateIngredientMovementTypeDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);
        try
        {
            var updated = await _service.UpdateAsync(id, dto, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> SoftDelete(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var ok = await _service.SoftDeleteAsync(id, cancellationToken);
            return ok ? NoContent() : NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
