namespace Wtt.App.Bridge;

// The messages between the UI and the host. Dates cross as yyyy-MM-dd with their ISO weekday; times as minutes from that
// day's midnight at the offset stored with each fact (1440 = 24:00); durations as whole minutes. Wtt.BridgeTypes
// writes the UI's declarations from these records, so a change here reaches the UI's type check.

/// <summary>A calendar date and its ISO weekday, 1 (Monday) to 7 (Sunday).</summary>
public sealed record CalendarDay(string Date, int Weekday);

public sealed record IsoWeek(int Year, int Number);

/// <summary>A stretch of one day, from and to minutes after its midnight, and how many minutes it lasts.</summary>
public sealed record DaySpan(int Start, int End, int Minutes);

/// <summary>Without a Monday, the current week.</summary>
public sealed record WeekRequest(string? Monday = null);

/// <summary>
/// A week from Monday to Sunday; previous and next are null at the oldest kept fact's week and at the current week. Today
/// is always there, whatever week is shown, and the clock holds everything the screen draws: every row's segments and now.
/// </summary>
public sealed record WeekView(
    IsoWeek Week,
    CalendarDay? Previous,
    CalendarDay? Next,
    IReadOnlyList<DayRow> Days,
    int Total,
    TodayView Today,
    Clock Clock);

/// <summary>Today's row and now, from the same reading of the clock as the week.</summary>
public sealed record TodayView(DayRow Row, ClockReading Now);

/// <summary>Where the timelines of the screen begin and end, in minutes after midnight: 06:00 or the earlier whole hour, to 24:00.</summary>
public sealed record Clock(int From, int To);

/// <summary>
/// One day of the week; start and end are null on a day without use. Its marks say what counts on it beside its times; its
/// place says whether it lies before, on or after today; its segments are its timeline in time order.
/// </summary>
public sealed record DayRow(
    CalendarDay Day,
    int? Start,
    int? End,
    int Break,
    int Total,
    bool Rebuilt,
    IReadOnlyList<DayMark> Marks,
    Place Place,
    IReadOnlyList<Segment> Segments,
    LunchView Lunch);

/// <summary>Where a day lies from today, by the laptop's date at the reading.</summary>
public enum Place
{
    Past,
    Today,
    Ahead,
}

/// <summary>What a stretch of a day's timeline is: work, the lunch pause, the evening pause or the use after it.</summary>
public enum SegmentKind
{
    Work,
    Lunch,
    EveningPause,
    EveningUse,
}

/// <summary>A stretch of a day's timeline in minutes after its midnight; running on today's stretch that reaches now.</summary>
public sealed record Segment(SegmentKind Kind, int Start, int End, bool Running);

/// <summary>
/// What counts on a day: a holiday booked whole or half, a public holiday or half a one, a Brückentag or half a one, or a
/// free weekday. A day off for two reasons carries a mark for each: a half public holiday beside a half Brückentag both halves.
/// </summary>
public enum MarkKind
{
    Booked,
    HalfBooked,
    PublicHoliday,
    HalfPublicHoliday,
    EmployerDay,
    HalfEmployerDay,
    FreeWeekday,
}

/// <summary>A mark of a day; a public holiday's carries the names of those that count, in the app's language.</summary>
public sealed record DayMark(MarkKind Kind, IReadOnlyList<string> Names);

public sealed record DayRequest(string Date);

/// <summary>What a pause that is no work is: the lunch, the night or the evening pause.</summary>
public enum PauseRole
{
    Lunch,
    Night,
    Evening,
}

public sealed record PauseView(int Start, int End, int Minutes, PauseRole Role);

/// <summary>Why the break is what it is: nothing deducted, the lunch pause whole, or the tier minimum above it.</summary>
public enum DeductionBasis
{
    None,
    PauseWhole,
    TierMinimum,
}

public sealed record LunchView(DaySpan? Pause, int Deducted, DeductionBasis Basis);

/// <summary>
/// A day; its work spans are the domain's work blocks without the pauses that are no work, its pauses only those — a pause
/// counted as work shows as work — and its Windows wakes are the times on this date when Windows woke alone and produced no use.
/// </summary>
public sealed record DayView(
    CalendarDay Day,
    CalendarDay Monday,
    int? Start,
    int? End,
    IReadOnlyList<DaySpan> WorkSpans,
    IReadOnlyList<PauseView> Pauses,
    IReadOnlyList<int> WindowsWakes,
    DaySpan? NightPause,
    LunchView Lunch,
    DaySpan? EveningPause,
    DaySpan? EveningUse,
    int Break,
    int Total,
    bool Rebuilt);

public sealed record StatusRequest;

/// <summary>An instant as the laptop's clock reads it now: the date and minutes after its midnight at the current offset.</summary>
public sealed record ClockReading(CalendarDay Day, int Minutes);

/// <summary>Recording: this session's Recorder holds its mutex and its coverage reached within 2 minutes.</summary>
public sealed record StatusView(bool Recording, ClockReading? LastRecorded);

public sealed record LunchRuleRequest;

public sealed record LunchWindow(int Start, int End);

public sealed record LunchTier(int Over, int Minimum);

/// <summary>The rule in force today; a prefilled rule has no date it applies from.</summary>
public sealed record LunchRuleView(LunchWindow Window, IReadOnlyList<LunchTier> Tiers, CalendarDay? ValidFrom, bool Prefilled);

/// <summary>
/// A rule to save. Values arrive as JSON numbers and are checked here, so a fraction of a minute is refused with its own
/// code rather than as a malformed message.
/// </summary>
public sealed record LunchRuleInput(LunchWindowInput Window, IReadOnlyList<LunchTierInput> Tiers);

public sealed record LunchWindowInput(decimal Start, decimal End);

public sealed record LunchTierInput(decimal Over, decimal Minimum);
