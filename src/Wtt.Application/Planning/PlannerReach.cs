using Wtt.Application.Ports;
using Wtt.Domain.Planning;
using Wtt.Domain.Time;

namespace Wtt.Application.Planning;

/// <summary>Today and the years the planner's switch reaches from it, read from the oldest kept fact.</summary>
internal sealed class PlannerReach(IFactJournal journal, TimeProvider clock)
{
    /// <exception cref="PlanRefusedException">The year lies outside the switch: <see cref="PlanRefusal.YearOutOfRange"/>.</exception>
    public async Task<(DateOnly Today, YearSwitch Switch)> ReachingAsync(int year)
    {
        var today = clock.GetLocalNow().LocalDate();
        var oldest = await journal.EarliestAsync();
        var range = YearSwitch.For(today, oldest?.LocalDate());
        return range.Reaches(year)
            ? (today, range)
            : throw new PlanRefusedException(PlanRefusal.YearOutOfRange, $"The planner shows {range.First} to {range.Last}, not {year}.");
    }
}
