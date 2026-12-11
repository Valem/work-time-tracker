using Wtt.Application.Ports;
using Wtt.Application.PublicHolidays;
using Wtt.Domain.Planning;

namespace Wtt.Application.Planning;

/// <summary>
/// A date of the year as the planner shows it, with what a click on it would change: in the bookings, its booking or
/// nothing; in the Brückentage, its Brückentag or nothing.
/// </summary>
public sealed record DayPlan(DayStatus Status, bool Past, bool Today, EditKind OnClick, EditKind OnEmployerClick);

public sealed record MonthPlan(int Month, IReadOnlyList<DayPlan> Days);

/// <summary>
/// One year of the plan: the years the switch reaches before and after it (null at its ends), today, the layout, the counts
/// with the carry-over into the year, whether the canton's public holidays of the year are loaded, every date month by
/// month, and the year's suggestions from today on, best first.
/// </summary>
public sealed record YearPlan(
    int Year,
    int? Previous,
    int? Next,
    DateOnly Today,
    YearLayout Layout,
    YearLedger Counts,
    CarryOver CarryOver,
    LoadState Load,
    IReadOnlyList<MonthPlan> Months,
    IReadOnlyList<Suggestion> Suggestions);

/// <summary>A date a drag would change, with the booking it would hold.</summary>
public sealed record PreviewDay(DateOnly Date, DayPart? Booking);

/// <summary>A date a drag in the Brückentage would change, with the Brückentag it would hold.</summary>
public sealed record PreviewEmployerDay(DateOnly Date, DayPart? EmployerDay);

/// <summary>
/// What a drag would do: book or set, else erase or remove; the dates it changes in its layer, the counts after it and the
/// change in counted half days.
/// </summary>
public sealed record DragPreview(
    DragMode Mode,
    IReadOnlyList<PreviewDay> Days,
    IReadOnlyList<PreviewEmployerDay> EmployerDays,
    YearLedger CountsAfter,
    HalfDays Change);

public enum EditKind
{
    Nothing,
    Booked,
    BookedWhole,
    BookedHalf,
    Removed,
    Ticked,
    Unticked,

    /// <summary>A drag in the Brückentage set every Monday–Friday date it covered whole.</summary>
    Set,
    SetWhole,
    SetHalf,
}

/// <summary>
/// What an edit changed — its kind, the first and last date changed, the change in counted half days — with the request
/// that reverses it and the year after it.
/// </summary>
public sealed record PlanEdit(EditKind Kind, DateOnly? From, DateOnly? To, HalfDays Change, PlanChange Reverse, YearPlan Year);

/// <summary>A public-holiday entry offered to tick — optional, part of the canton or of a kind not known — and whether it is ticked.</summary>
public sealed record OfferedHoliday(PublicHolidayEntry Entry, bool Ticked);

/// <summary>
/// «Mein Jahr»'s carry-over: the number typed for the year, or null where the proposal applies; the proposal from last
/// year's left, and whether it is provisional.
/// </summary>
public sealed record CarryOverSetting(HalfDays? Typed, HalfDays Proposal, bool Provisional);

/// <summary>
/// «Mein Jahr» of a year: the settings in force on its 1 January — yearly days null where prefilled — the carry-over, the
/// offered public holidays of the year with their ticks, the load state, and the source with its licence.
/// </summary>
public sealed record SettingsView(
    int Year,
    int Pensum,
    IReadOnlyList<WorkShare> MondayToFriday,
    HalfDays? YearlyDays,
    HalfDays PrefilledYearlyDays,
    Canton? Canton,
    CarryOverSetting CarryOver,
    IReadOnlyList<OfferedHoliday> Offered,
    LoadState Load,
    HolidaySource Source);

/// <summary>
/// «Mein Jahr» as entered: yearly days null to keep them prefilled, canton null for none, carry-over null where the field
/// is empty and the proposal applies.
/// </summary>
public sealed record SettingsInput(int Pensum, IReadOnlyList<WorkShare> MondayToFriday, HalfDays? YearlyDays, Canton? Canton, HalfDays? CarryOver);

/// <summary>A year's calendar entries and their iCalendar text, for the host to write where the person chooses.</summary>
public sealed record CalendarFile(int Year, IReadOnlyList<CalendarEntry> Entries, string Text);
