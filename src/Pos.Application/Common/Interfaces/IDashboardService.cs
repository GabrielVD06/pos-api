using Pos.Application.Features.Dashboard;

namespace Pos.Application.Common.Interfaces;

public interface IDashboardService
{
    Task<DashboardLayoutDto> GetLayoutAsync(CancellationToken cancellationToken = default);

    Task<DashboardLayoutDto> UpdateLayoutAsync(
        DashboardLayoutDto layout,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DashboardWidgetDefinitionDto>> GetCatalogAsync(
        CancellationToken cancellationToken = default);
}
