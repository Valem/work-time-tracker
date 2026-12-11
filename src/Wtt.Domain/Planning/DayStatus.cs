namespace Wtt.Domain.Planning;

/// <summary>
/// What a date is, in this precedence: a public holiday that counts — also on a weekend or a free weekday; else a
/// Brückentag; else the weekend; else a free weekday; else a workday.
/// </summary>
public enum DayKind
{
    Workday,
    Weekend,
    FreeWeekday,
    EmployerDay,
    PublicHoliday,
}

/// <summary>A public-holiday entry on a date: whether it counts — by itself or ticked — and whether the person ticked it.</summary>
public sealed record PublicHolidayOnDay(PublicHolidayEntry Entry, bool Counts, bool Ticked);

/// <summary>
/// Why a date is off: the public-holiday entries on it as the plan judges each, and the employer's Brückentag, whole or
/// half. What they take together is <see cref="Takes"/>.
/// </summary>
public sealed record DayOff(IReadOnlyList<PublicHolidayOnDay> PublicHolidays, DayPart? EmployerDay)
{
    public static DayOff None { get; } = new([], null);

    public bool IsEmpty => PublicHolidays.Count == 0 && EmployerDay is null;

    public bool PublicHolidayCounts => PublicHolidays.Any(entry => entry.Counts);

    public bool Offered => PublicHolidays.Any(entry => entry.Entry.Offered);

    public bool Ticked => PublicHolidays.Any(entry => entry.Ticked);

    public IReadOnlyList<PublicHolidayEntry> CountingPublicHolidays => [.. PublicHolidays.Where(entry => entry.Counts).Select(entry => entry.Entry)];

    /// <summary>The share the public holidays that count take: the largest of theirs, none when none counts.</summary>
    public WorkShare PublicHolidayTakes =>
        PublicHolidays.Where(entry => entry.Counts).Select(entry => entry.Entry.Share.AsShare()).DefaultIfEmpty(WorkShare.None).Max();

    public WorkShare EmployerDayTakes => EmployerDay?.AsShare() ?? WorkShare.None;

    /// <summary>What the public holidays and the Brückentag take together: a half and a half add up to a whole.</summary>
    public WorkShare Takes => PublicHolidayTakes.Plus(EmployerDayTakes);
}

/// <summary>One date as the plan makes it — derived, never stored.</summary>
/// <param name="WeekdayShare">The weekday's share in the settings in force, before any day off takes from it.</param>
/// <param name="Share">The work share left once the date's days off took theirs: what a booking can count.</param>
/// <param name="Tip">One holiday day here joins days off: «Tipp».</param>
public sealed record DayStatus(
    DateOnly Date,
    DayKind Kind,
    WorkShare WeekdayShare,
    WorkShare Share,
    DayPart? Booking,
    HalfDays Counted,
    bool Tip,
    DayOff Off)
{
    public bool Bookable => Share != WorkShare.None;

    /// <summary>The work the date still holds: its share less what its booking counts.</summary>
    public HalfDays WorkLeft => Share.Amount() - Counted;

    /// <summary>
    /// The share the public holidays that count on the date show as — none when none counts. A half one shows as half beside
    /// half a day's work, and beside a half Brückentag taking the other half of a working weekday; where no work share is
    /// left beside it otherwise — a weekend, a free weekday — it shows whole. What a booking counts follows
    /// <see cref="Share"/> alone.
    /// </summary>
    public WorkShare PublicHolidayShare =>
        Off.PublicHolidayTakes switch
        {
            WorkShare.None => WorkShare.None,
            WorkShare.Whole => WorkShare.Whole,
            _ when Share != WorkShare.None || HalfBesideHalf => WorkShare.Half,
            _ => WorkShare.Whole,
        };

    /// <summary>The share the date's Brückentag shows as: its own, whole or half; none without one.</summary>
    public WorkShare EmployerDayShare => Off.EmployerDay?.AsShare() ?? WorkShare.None;

    /// <summary>The public holidays that count on the date, whose names it shows.</summary>
    public IReadOnlyList<PublicHolidayEntry> CountingPublicHolidays => Off.CountingPublicHolidays;

    private bool HalfBesideHalf =>
        Off.PublicHolidayTakes == WorkShare.Half && Off.EmployerDay == DayPart.Half && WeekdayShare == WorkShare.Whole;
}

/// <summary>
/// A year's holiday days: the yearly days, those carried over from last year, those counted before today, those from today
/// on, and what is left.
/// </summary>
public sealed record YearLedger(HalfDays Yearly, HalfDays CarriedOver, HalfDays Taken, HalfDays Planned, HalfDays Left)
{
    /// <summary>The days there are to take: yearly and carried over.</summary>
    public HalfDays Available => Yearly + CarriedOver;

    public int TakenPermille => Permille(Taken);

    public int PlannedPermille => Permille(Planned);

    private int Permille(HalfDays part) =>
        Available.Value <= 0 ? 0 : (int)Math.Round(part.Value * 1000m / Available.Value, MidpointRounding.AwayFromZero);
}

/// <summary>What a drag does to the dates it covers in its layer: book or set, else erase or remove.</summary>
public enum DragMode
{
    Book,
    Erase,
}

/// <summary>What a gesture changes: the person's bookings, or the employer's Brückentage.</summary>
public enum PlanLayer
{
    Bookings,
    EmployerDays,
}
