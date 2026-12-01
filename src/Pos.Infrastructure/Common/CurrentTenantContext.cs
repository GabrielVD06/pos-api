using Pos.Application.Common.Interfaces;

namespace Pos.Infrastructure.Common;

public sealed class CurrentTenantContext : ICurrentTenantContext
{
    public Guid? TenantId { get; set; }
    public Guid? UserId { get; set; }
}
