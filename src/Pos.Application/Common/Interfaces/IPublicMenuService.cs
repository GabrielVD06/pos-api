using Pos.Application.Features.PublicMenu;

namespace Pos.Application.Common.Interfaces;

public interface IPublicMenuService
{
    Task<PublicMenuDto?> GetByTenantSlugAsync(string tenantSlug, CancellationToken cancellationToken = default);
}
