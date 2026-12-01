using Pos.Application.Features.Sales.Bills;

namespace Pos.Application.Common.Interfaces;

public interface ITenantSettingsService
{
    Task<TenantSettingsDto> GetAsync(CancellationToken cancellationToken = default);

    Task<TenantSettingsDto> UpdateAsync(UpdateTenantSettingsDto dto, CancellationToken cancellationToken = default);

    Task<TenantSettingsDto> SetLogoAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default);

    Task<TenantSettingsDto> RemoveLogoAsync(CancellationToken cancellationToken = default);
}
