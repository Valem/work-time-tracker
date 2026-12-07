using Wtt.Domain.Presence;
using Wtt.Domain.Rules;
using Wtt.Domain.Time;
using Wtt.Domain.Workdays;
using static Wtt.App.Bridge.BridgeValues;

namespace Wtt.App.Bridge;

/// <summary>What the domain derived, as the bridge carries it: every number is the domain's, only re-expressed in minutes.</summary>
internal static class Views
{
    /// <summary>
    /// Where the screen's clock begins unless something it draws lies earlier. The week screen's hour-label thinning
    /// (styles.css) has one rule per possible start — a whole hour from 00:00 to 06:00 — so a later or uneven start needs
    /// rules of its own there.
    /// </summary>
    private const int ClockStart = 6 * 60;

    private const int MinutesPerHour = 60;

    /// <summary>
    /// A day of the week as the reading <paramref name="now"/> places it. Today's use still open ends at the reading, rounded
    /// to the minute as every use is, so the segment ending there is the one running.
    /// </summary>
    public static DayRow Row(Workday day, IReadOnlyList<DayMark> marks, DateTimeOffset now)
    {
        var place = PlaceOf(day.Date, now.LocalDate());
        DateTimeOffset? openUntil = place == Place.Today ? now.RoundToMinute() : null;
        return new DayRow(
            Day(day.Date),
            day.Start is { } start ? MinutesOn(start, day.Date) : null,
            day.End is { } end ? MinutesOn(end, day.Date) : null,
            Minutes(day.Break),
            Minutes(day.Total),
            day.IsRebuilt,
            marks,
            place,
            SegmentsOf(day, openUntil),
            LunchOf(day));
    }

    /// <summary>From 06:00, or the earlier whole hour where a segment of the given rows or now lies before it, to 24:00.</summary>
    public static Clock ClockOf(IEnumerable<DayRow> rows, ClockReading now)
    {
        var earliest = rows
            .SelectMany(row => row.Segments)
            .Select(segment => segment.Start)
            .Append(now.Minutes)
            .Append(ClockStart)
            .Min();
        return new Clock(earliest / MinutesPerHour * MinutesPerHour, MinutesPerDay);
    }

    public static DayView Of(Workday day) => new(
        Day(day.Date),
        Day(WorkWeek.MondayOf(day.Date)),
        day.Start is { } start ? MinutesOn(start, day.Date) : null,
        day.End is { } end ? MinutesOn(end, day.Date) : null,
        day.WorkSpans.Select(span => Span(span.Start, span.End, day.Date)).ToList(),
        day.PausesNotWorked.Select(pause => Pause(pause, RoleOf(pause, day), day.Date)).ToList(),
        day.WindowsWakes.Select(wake => MinutesOn(wake, day.Date)).ToList(),
        SpanOf(day.NightPause, day.Date),
        LunchOf(day),
        SpanOf(day.EveningPause, day.Date),
        EveningUse(day),
        Minutes(day.Break),
        Minutes(day.Total),
        day.IsRebuilt);

    public static LunchRuleView Of(LunchRule rule)
    {
        var prefilled = ReferenceEquals(rule, LunchRule.Prefilled);
        return new LunchRuleView(
            new LunchWindow(Minutes(rule.Window.Start.ToTimeSpan()), Minutes(rule.Window.End.ToTimeSpan())),
            rule.Tiers.Select(tier => new LunchTier(Minutes(tier.Over), Minutes(tier.Minimum))).ToList(),
            prefilled ? null : Day(rule.ValidFrom),
            prefilled);
    }

    private static Place PlaceOf(DateOnly date, DateOnly today) =>
        date < today ? Place.Past : date == today ? Place.Today : Place.Ahead;

    /// <summary>The day's own spans — work, lunch pause, evening pause, the use after it — in time order, never cut or joined.</summary>
    private static List<Segment> SegmentsOf(Workday day, DateTimeOffset? openUntil)
    {
        var stretches = day.WorkSpans.Select(span => (Kind: SegmentKind.Work, span.Start, span.End)).ToList();
        if (day.Lunch.Pause is { } lunch)
        {
            stretches.Add((SegmentKind.Lunch, lunch.Start, lunch.End));
        }

        if (day.EveningPause is { } evening)
        {
            stretches.Add((SegmentKind.EveningPause, evening.Start, evening.End));
        }

        if (EveningUseSpan(day) is (var from, var to))
        {
            stretches.Add((SegmentKind.EveningUse, from, to));
        }

        return
        [
            .. stretches
                .OrderBy(stretch => stretch.Start)
                .Select(stretch => new Segment(
                    stretch.Kind,
                    MinutesOn(stretch.Start, day.Date),
                    MinutesOn(stretch.End, day.Date),
                    stretch.End == openUntil)),
        ];
    }

    private static LunchView LunchOf(Workday day) =>
        new(SpanOf(day.Lunch.Pause, day.Date), Minutes(day.Lunch.Deducted), BasisOf(day.Lunch.Basis));

    /// <summary>The use after the evening pause: from the pause's end, as many minutes as the domain counted.</summary>
    private static DaySpan? EveningUse(Workday day) =>
        EveningUseSpan(day) is (var from, var to) ? Span(from, to, day.Date) : null;

    private static (DateTimeOffset From, DateTimeOffset To)? EveningUseSpan(Workday day) =>
        day.EveningPause is { } evening && day.EveningUse > TimeSpan.Zero
            ? (evening.End, evening.End + day.EveningUse)
            : null;

    private static PauseView Pause(Pause pause, PauseRole role, DateOnly date) =>
        new(MinutesOn(pause.Start, date), MinutesOn(pause.End, date), Minutes(pause.Duration), role);

    private static PauseRole RoleOf(Pause pause, Workday day) =>
        ReferenceEquals(pause, day.NightPause) ? PauseRole.Night
        : ReferenceEquals(pause, day.Lunch.Pause) ? PauseRole.Lunch
        : ReferenceEquals(pause, day.EveningPause) ? PauseRole.Evening
        : throw new ArgumentException("A pause counted as work has no role in the day view.", nameof(pause));

    private static DaySpan? SpanOf(Pause? pause, DateOnly date) => pause is null ? null : Span(pause.Start, pause.End, date);

    private static DeductionBasis BasisOf(LunchBasis basis) => basis switch
    {
        LunchBasis.None => DeductionBasis.None,
        LunchBasis.PauseWhole => DeductionBasis.PauseWhole,
        LunchBasis.TierMinimum => DeductionBasis.TierMinimum,
        _ => throw new ArgumentOutOfRangeException(nameof(basis), basis, "Unknown lunch basis."),
    };
}
