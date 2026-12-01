using Pos.Application.Features.KitchenPrinters;

namespace Pos.Application.Common.Interfaces;

public interface IHostPrintAgentPackageService
{
    Task<HostPrintAgentPackage> BuildSetupAsync(
        HostPrintAgentPackageRequest request,
        string apiUrl,
        CancellationToken cancellationToken = default);

    HostPrintAgentPackage BuildRuntime(string token);
}
