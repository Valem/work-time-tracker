using Wtt.Domain.Planning;

namespace Wtt.Application.Ports;

/// <summary>
/// Every «Mein Jahr» save in the order saved; the bookings, ticked public-holiday entries and Brückentage on the dates read;
/// and every carry-over number typed.
/// </summary>
public sealed record PlanInputs(
    IReadOnlyList<PlanSettings> Settings,
    IReadOnlyDictionary<DateOnly, DayPart> Bookings,
    IReadOnlySet<HolidayTick> Ticks,
    IReadOnlyDictionary<DateOnly, DayPart> EmployerDays,
    IReadOnlyList<CarryOverNumber> CarryOverNumbers)
{
    public HolidayPlan Plan => new(Bookings, Ticks, EmployerDays);
}

/// <summary>
/// The carry-over «Mein Jahr» saves for its year: the number the person typed, or none where they emptied the field and the
/// proposal applies again.
/// </summary>
public sealed record CarryOverInput(int Year, HalfDays? Typed);

/// <summary>How the planner lays out the year's months.</summary>
public enum YearLayout
{
    Columns,
    Rows,
}

/// <summary>
/// The person's plan: «Mein Jahr» settings, bookings, ticks, Brückentage, typed carry-over numbers and the chosen layout.
/// </summary>
public interface IPlanStore
{
    /// <summary>
    /// Every saved setting and typed carry-over number, and the bookings, ticks and Brückentage from <paramref name="from"/>
    /// to <paramref name="to"/>, both included.
    /// </summary>
    Task<PlanInputs> ReadAsync(DateOnly from, DateOnly to);

    /// <summary>The earliest year holding a booking or a typed carry-over number; null where none does.</summary>
    Task<int?> FirstEntryYearAsync();

    /// <summary>Sets each changed booking, tick and Brückentag to its state after the change, in one write.</summary>
    Task ApplyAsync(PlanChange change);

    /// <summary>
    /// Saves the settings and, in the same write, the change the save makes to ticks and the year's carry-over: stored where
    /// typed, removed where empty.
    /// </summary>
    /// <exception cref="ArgumentException">The carry-over is for another year than the settings, or outside ±366 days.</exception>
    Task SaveSettingsAsync(PlanSettings settings, PlanChange ticksCleared, CarryOverInput carryOver);

    Task<YearLayout> LayoutAsync();

    Task SaveLayoutAsync(YearLayout layout);
}
