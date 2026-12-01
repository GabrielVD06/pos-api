using Microsoft.AspNetCore.Mvc;
using Pos.Api.Authorization;
using Pos.Application.Authorization;
using Pos.Application.Common.Interfaces;
using Pos.Application.Features.Inventory;

namespace Pos.Api.Controllers;

[ApiController]
[RequireFeature(FeatureCodes.ServiceSalon)]
[Route("api/[controller]")]
public sealed class InventoryController : ControllerBase
{
    private readonly IInventoryAvailabilityService _inventory;

    public InventoryController(IInventoryAvailabilityService inventory) => _inventory = inventory;

    [HttpPost("check-availability")]
    public async Task<ActionResult<StockAvailabilityResultDto>> CheckAvailability(
        [FromBody] StockAvailabilityCheckDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        return Ok(await _inventory.CheckLinesAsync(dto, cancellationToken));
    }
}
