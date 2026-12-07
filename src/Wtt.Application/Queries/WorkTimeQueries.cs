using Wtt.Application.Ports;
using Wtt.Domain.Time;
using Wtt.Domain.Workdays;

namespace Wtt.Application.Queries;

public sealed class WorkTimeQueries(
    PresenceReader presence,
    ICoverageLog coverage,
    ILunchRules rules,
    IWorkdayCalculator calculator,
    TimeProvider clock) : IWorkTimeQueries
{
    private static readonly TimeSpan RecordingGrace = TimeSpan.FromMinutes(2);

    public Task<WorkWeek> GetWeekAsync(DateOnly monday) => WeekUntilAsync(monday, clock.GetUtcNow());

    public async Task<WeekAt> GetWeekAtAsync(DateOnly? monday)
    {
        var now = clock.GetLocalNow();
        var today = now.LocalDate();
        var week = await WeekUntilAsync(monday ?? WorkWeek.MondayOf(today), now);
        var todayInWeek = week.Days.FirstOrDefault(day => day.Date == today);
        return new WeekAt(week, todayInWeek ?? await DayUntilAsync(today, now), now);
    }

    public Task<Workday> GetDayAsync(DateOnly date) => DayUntilAsync(date, clock.GetUtcNow());

    public async Task<RecordingStatus> GetRecordingStatusAsync()
    {
        var now = clock.GetUtcNow();
        var spans = await coverage.ReadAsync(new Interval(DateTimeOffset.MinValue, now.AddMinutes(1)));
        if (spans.Count == 0)
        {
            return new RecordingStatus(IsRecording: false, LastRecorded: null);
        }

        var lastRecorded = spans.Max(span => span.To);
        return new RecordingStatus(now - lastRecorded <= RecordingGrace, lastRecorded);
    }

    private async Task<WorkWeek> WeekUntilAsync(DateOnly monday, DateTimeOffset now)
    {
        var timeline = await presence.AroundAsync(monday, monday.AddDays(6), now);
        var days = new List<Workday>();
        foreach (var date in WorkWeek.DaysOf(monday))
        {
            days.Add(calculator.Calculate(date, timeline, await rules.InForceOnAsync(date)));
        }

        return WorkWeek.Of(monday, days);
    }

    private async Task<Workday> DayUntilAsync(DateOnly date, DateTimeOffset now)
    {
        var timeline = await presence.AroundAsync(date, date, now);
        return calculator.Calculate(date, timeline, await rules.InForceOnAsync(date));
    }
}
