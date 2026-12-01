using Pos.Application.Features.Sales.Counter;

namespace Pos.Application.Common.Interfaces;

public interface ICounterSaleService
{
    Task<CounterSaleQuoteDto> QuoteAsync(CounterSaleDto dto, CancellationToken cancellationToken = default);

    Task<CounterSaleResultDto> CheckoutAsync(CounterSaleDto dto, CancellationToken cancellationToken = default);
}
