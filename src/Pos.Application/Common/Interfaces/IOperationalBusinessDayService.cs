using Pos.Domain.Enums;

namespace Pos.Application.Common.Interfaces;

public sealed record EffectiveOperationalDay(
    DateOnly BusinessDate,
    DateOnly ClockBusinessDate,
    bool IsAdvancedBeyondClock,
    int OperationalDayCutoffHour,
    DailyClosureStatus ClosureStatus);

public interface IOperationalBusinessDayService
{
    Task<EffectiveOperationalDay> ResolveAsync(CancellationToken cancellationToken = default);
}
