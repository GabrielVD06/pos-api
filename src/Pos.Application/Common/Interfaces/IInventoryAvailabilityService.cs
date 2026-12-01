using Pos.Application.Features.Inventory;
using Pos.Application.Features.Sales.SalesOrders;
using Pos.Domain.Entities;

namespace Pos.Application.Common.Interfaces;

public interface IInventoryAvailabilityService
{
    Task<StockAvailabilityResultDto> CheckLinesAsync(
        StockAvailabilityCheckDto dto,
        CancellationToken cancellationToken = default);

    Task<StockAvailabilityResultDto> CheckKitchenBatchAsync(
        Guid salesOrderId,
        IReadOnlyList<AddSalesOrderLineDto> newLines,
        CancellationToken cancellationToken = default);

    Task<StockAvailabilityResultDto> CheckOrdersForPaymentAsync(
        IReadOnlyList<Guid> salesOrderIds,
        CancellationToken cancellationToken = default);

    Task<StockAvailabilityResultDto> CheckOrdersForPaymentFromEntitiesAsync(
        IReadOnlyList<SalesOrder> orders,
        CancellationToken cancellationToken = default);

    void EnsureAvailable(StockAvailabilityResultDto result);
}
