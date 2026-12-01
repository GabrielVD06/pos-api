using Pos.Application.Features.Sales.Bills;

namespace Pos.Application.Common.Interfaces;

public interface IBreBQrService
{
    Task<BreBQrDto> CreateAsync(decimal amount, CancellationToken cancellationToken = default);
}
