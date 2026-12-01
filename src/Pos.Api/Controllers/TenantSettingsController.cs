using Microsoft.AspNetCore.Mvc;
using Pos.Api.Authorization;
using Pos.Application.Authorization;
using Pos.Application.Common.Interfaces;
using Pos.Application.Features.Sales.Bills;

namespace Pos.Api.Controllers;

[ApiController]
[RequireFeature(FeatureCodes.SettingsTenant)]
[Route("api/tenant/settings")]
public sealed class TenantSettingsController : ControllerBase
{
    private readonly ITenantSettingsService _service;

    public TenantSettingsController(ITenantSettingsService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<TenantSettingsDto>> Get(CancellationToken cancellationToken = default) =>
        Ok(await _service.GetAsync(cancellationToken));

    [HttpPut]
    public async Task<ActionResult<TenantSettingsDto>> Update(
        [FromBody] UpdateTenantSettingsDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        try
        {
            return Ok(await _service.UpdateAsync(dto, cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("logo")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<TenantSettingsDto>> SetLogo(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Image file is required." });

        try
        {
            await using var stream = file.OpenReadStream();
            return Ok(await _service.SetLogoAsync(stream, file.FileName, cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("logo")]
    public async Task<ActionResult<TenantSettingsDto>> RemoveLogo(
        CancellationToken cancellationToken = default) =>
        Ok(await _service.RemoveLogoAsync(cancellationToken));
}
