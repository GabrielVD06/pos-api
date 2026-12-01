using Pos.Application.Features.Reports;

namespace Pos.Application.Common.Interfaces;

public interface IStrategicAnalyticsService
{
    Task<StrategicJsonReportDocument> GetReportAsync(
        string reportType,
        DateOnly startDate,
        DateOnly endDate,
        int? forecastDays,
        bool refresh,
        bool includeAiInsights,
        CancellationToken cancellationToken = default);
}
