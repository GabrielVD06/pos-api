using Microsoft.AspNetCore.Mvc;
using Pos.Api.Authorization;
using Pos.Application.Authorization;
using Pos.Application.Common.Interfaces;
using Pos.Application.Features.Sales.Counter;

namespace Pos.Api.Controllers;

[ApiController]
[RequireFeature(FeatureCodes.PaymentsCheckout)]
[Route("api/[controller]")]
public sealed class CounterSalesController : ControllerBase
{
    private readonly ICounterSaleService _sales;

    public CounterSalesController(ICounterSaleService sales) => _sales = sales;

    [HttpPost("quote")]
    public async Task<ActionResult<CounterSaleQuoteDto>> Quote(
        CounterSaleDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _sales.QuoteAsync(dto, cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("checkout")]
    public async Task<ActionResult<CounterSaleResultDto>> Checkout(
        CounterSaleDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _sales.CheckoutAsync(dto, cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
