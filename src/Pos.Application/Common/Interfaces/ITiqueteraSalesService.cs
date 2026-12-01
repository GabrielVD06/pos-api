using Pos.Application.Features.Sales.LunchTickets;

namespace Pos.Application.Common.Interfaces;

public interface ITiqueteraSalesService
{
    Task<SellTiqueteraPackResultDto> SellPackAsync(
        SellTiqueteraPackDto dto,
        CancellationToken cancellationToken = default);
}
