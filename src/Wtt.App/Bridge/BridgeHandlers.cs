using Wtt.App.Data;
using Wtt.Domain.Rules;
using Wtt.Domain.Time;
using Wtt.Domain.Workdays;
using static Wtt.App.Bridge.BridgeValues;

namespace Wtt.App.Bridge;

/// <summary>
/// Answers each message type from the application's queries and the holiday planner; <see cref="BridgeContract"/> binds
/// each handler to its message. The host supplies the navigation and the calendar — the current week, previous and next
/// Mondays, ISO weeks, the planner's months and days — so the UI never steps a date or reads a clock.
/// </summary>
internal sealed class BridgeHandlers(Task<AppServices> services, Func<bool> recorderRunning, TimeProvider clock, ISaveDialog saveDialog)
{
    public PlannerHandlers Planner { get; } = new(services, clock);

    public CalendarHandlers Calendar { get; } = new(services, saveDialog);

    /// <summary>
    /// The week's days with their times, timelines and, beside them, the marks of what counts on each; showing it needs its
    /// public holidays. Week, today, places and the clock all come from one reading of the clock.
    /// </summary>
    public async Task<WeekView> WeekAsync(WeekRequest request)
    {
        DateOnly? asked = request.Monday is null ? null : Monday(request.Monday);
        var app = await services;
        var at = await app.Queries.GetWeekAtAsync(asked);
        var monday = at.Week.Monday;
        var sunday = monday.AddDays(6);
        var today = at.Now.LocalDate();
        var current = WorkWeek.MondayOf(today);
        await app.Needs.NeedAsync(monday, sunday);
        var marks = await MarksAsync(app, monday, sunday);
        var rows = at.Week.Days.Select(day => Views.Row(day, marks.GetValueOrDefault(day.Date) ?? [], at.Now)).ToList();
        var todayRow = rows.Find(row => row.Place == Place.Today)
            ?? Views.Row(at.Today, (await MarksAsync(app, today, today)).GetValueOrDefault(today) ?? [], at.Now);
        var now = Reading(at.Now);
        var oldest = await app.Journal.EarliestAsync() is { } earliest ? WorkWeek.MondayOf(earliest.LocalDate()) : current;
        return new WeekView(
            WeekOf(monday),
            monday > oldest ? Day(monday.AddDays(-7)) : null,
            monday < current ? Day(monday.AddDays(7)) : null,
            rows,
            Minutes(at.Week.Total),
            new TodayView(todayRow, now),
            Views.ClockOf(rows.Append(todayRow), now));
    }

    public async Task<DayView> DayAsync(DayRequest request)
    {
        var date = Date(request.Date);
        var app = await services;
        return Views.Of(await app.Queries.GetDayAsync(date));
    }

    public async Task<StatusView> StatusAsync(StatusRequest request)
    {
        var app = await services;
        var status = await app.Queries.GetRecordingStatusAsync();
        var lastRecorded = status.LastRecorded is { } at ? Reading(TimeZoneInfo.ConvertTime(at, clock.LocalTimeZone)) : null;
        return new StatusView(status.IsRecording && recorderRunning(), lastRecorded);
    }

    public async Task<LunchRuleView> LunchRuleAsync(LunchRuleRequest request)
    {
        var app = await services;
        return Views.Of(await app.Rules.InForceOnAsync(Today()));
    }

    public async Task<LunchRuleView> SaveLunchRuleAsync(LunchRuleInput input)
    {
        var (window, tiers) = LunchRuleInputs.Read(input);
        var app = await services;
        LunchRule saved;
        try
        {
            saved = await app.Rules.SaveAsync(window, tiers);
        }
        catch (ArgumentException refused)
        {
            throw new BridgeRefusalException(RefusalCode.InvalidRule, refused);
        }

        return Views.Of(saved);
    }

    private static async Task<Dictionary<DateOnly, IReadOnlyList<DayMark>>> MarksAsync(AppServices app, DateOnly from, DateOnly to) =>
        (await app.Planner.StatusesAsync(from, to)).ToDictionary(status => status.Date, PlanViews.Marks);

    /// <summary>Today is the laptop's date now; every other date comes from the facts' own offsets.</summary>
    private DateOnly Today() => clock.GetLocalNow().LocalDate();
}
