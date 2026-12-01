using Pos.Application.Features.Reports;

namespace Pos.Application.Common.Interfaces;

public interface IStrategicAiInsightService
{
    Task<StrategicAiInsightsDto> GenerateInsightsAsync(
        StrategicJsonReportDocument document,
        CancellationToken cancellationToken = default);
}
