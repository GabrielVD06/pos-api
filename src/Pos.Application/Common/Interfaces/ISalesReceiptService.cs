using Pos.Application.Features.Sales.SalesReceipts;
using Pos.Domain.Entities;

namespace Pos.Application.Common.Interfaces;

public interface ISalesReceiptService
{
    Task<SalesReceiptModel> BuildModelAsync(Bill bill, TenantSettings settings, CancellationToken cancellationToken = default);

    Task<SalesReceiptFilesDto> GenerateFilesAsync(
        SalesReceiptModel model,
        CancellationToken cancellationToken = default);
}
