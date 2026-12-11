namespace Wtt.Domain.Planning;

/// <summary>A booking on one date before and after a change; null where there is none.</summary>
public sealed record BookingChange(DateOnly Date, DayPart? Before, DayPart? After);

/// <summary>The tick of one public-holiday entry — its date and share — before and after a change.</summary>
public sealed record TickChange(DateOnly Date, DayPart Share, bool Before, bool After)
{
    public HolidayTick Tick => new(Date, Share);
}

/// <summary>The employer's Brückentag on one date before and after a change; null where there is none.</summary>
public sealed record EmployerDayChange(DateOnly Date, DayPart? Before, DayPart? After);

/// <summary>
/// The bookings, ticks and Brückentage a gesture changes, each with its state before and after; its inverse undoes it.
/// </summary>
public sealed record PlanChange(IReadOnlyList<BookingChange> Bookings, IReadOnlyList<TickChange> Ticks, IReadOnlyList<EmployerDayChange> EmployerDays)
{
    public static PlanChange None { get; } = new([], [], []);

    public bool IsEmpty => Bookings.Count == 0 && Ticks.Count == 0 && EmployerDays.Count == 0;

    public static PlanChange OfBookings(IReadOnlyList<BookingChange> bookings) => new(bookings, [], []);

    public static PlanChange OfBooking(DateOnly date, DayPart? before, DayPart? after) =>
        before == after ? None : OfBookings([new BookingChange(date, before, after)]);

    public static PlanChange OfTick(HolidayTick tick, bool before, bool after) =>
        before == after ? None : new([], [new TickChange(tick.Date, tick.Share, before, after)], []);

    public static PlanChange OfEmployerDays(IReadOnlyList<EmployerDayChange> employerDays) => new([], [], employerDays);

    public static PlanChange OfEmployerDay(DateOnly date, DayPart? before, DayPart? after) =>
        before == after ? None : OfEmployerDays([new EmployerDayChange(date, before, after)]);

    public PlanChange Inverse() => new(
        [.. Bookings.Select(change => change with { Before = change.After, After = change.Before })],
        [.. Ticks.Select(change => change with { Before = change.After, After = change.Before })],
        [.. EmployerDays.Select(change => change with { Before = change.After, After = change.Before })]);
}

/// <summary>
/// The person's entries, each per date: their bookings — whole or half — the offered public-holiday entries they ticked,
/// and the employer's Brückentage — whole or half, Monday to Friday.
/// </summary>
public sealed class HolidayPlan(
    IReadOnlyDictionary<DateOnly, DayPart> bookings,
    IReadOnlySet<HolidayTick> ticks,
    IReadOnlyDictionary<DateOnly, DayPart> employerDays)
{
    public static HolidayPlan Empty { get; } = new(new Dictionary<DateOnly, DayPart>(), new HashSet<HolidayTick>(), new Dictionary<DateOnly, DayPart>());

    public IReadOnlyDictionary<DateOnly, DayPart> Bookings => bookings;

    public IReadOnlySet<HolidayTick> Ticks => ticks;

    public IReadOnlyDictionary<DateOnly, DayPart> EmployerDays => employerDays;

    public DayPart? BookingOn(DateOnly date) => bookings.TryGetValue(date, out var part) ? part : null;

    public bool IsTicked(HolidayTick tick) => ticks.Contains(tick);

    public DayPart? EmployerDayOn(DateOnly date) => employerDays.TryGetValue(date, out var part) ? part : null;

    /// <summary>The plan with each changed booking, tick and Brückentag set to its state after the change.</summary>
    public HolidayPlan With(PlanChange change)
    {
        var changedTicks = new HashSet<HolidayTick>(ticks);
        foreach (var tick in change.Ticks)
        {
            if (tick.After)
            {
                changedTicks.Add(tick.Tick);
            }
            else
            {
                changedTicks.Remove(tick.Tick);
            }
        }

        return new HolidayPlan(
            Changed(bookings, change.Bookings.Select(booking => (booking.Date, booking.After))),
            changedTicks,
            Changed(employerDays, change.EmployerDays.Select(employerDay => (employerDay.Date, employerDay.After))));
    }

    private static Dictionary<DateOnly, DayPart> Changed(IReadOnlyDictionary<DateOnly, DayPart> parts, IEnumerable<(DateOnly Date, DayPart? After)> changes)
    {
        var changed = new Dictionary<DateOnly, DayPart>(parts);
        foreach (var (date, after) in changes)
        {
            if (after is { } part)
            {
                changed[date] = part;
            }
            else
            {
                changed.Remove(date);
            }
        }

        return changed;
    }
}
