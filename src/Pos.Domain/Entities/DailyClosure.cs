using Pos.Domain.Common;
using Pos.Domain.Enums;

namespace Pos.Domain.Entities;

public class DailyClosure : EntityBase, ITenantScoped
{
    public Guid TenantId { get; set; }
    public DateOnly BusinessDate { get; set; }
    public DailyClosureStatus Status { get; set; } = DailyClosureStatus.Open;
    public DateTime? ClosedAtUtc { get; set; }
    public Guid? ClosedByUserId { get; set; }
    public string? Notes { get; set; }
    public string? PlanillaPdfRelativePath { get; set; }
    public decimal PlanillaTotalSales { get; set; }
    public decimal PlanillaTotalEgresos { get; set; }
    public decimal? PlanillaOverShort { get; set; }

    public User? ClosedByUser { get; set; }
}
