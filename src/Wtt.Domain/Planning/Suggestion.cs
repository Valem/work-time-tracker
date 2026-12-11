namespace Wtt.Domain.Planning;

/// <summary>
/// A stretch where few holiday days buy many days off in a row, «Vorschlag»: its first and last date, the days in it, what
/// it costs, and the bookings booking it would make.
/// </summary>
public sealed record Suggestion(DateOnly From, DateOnly To, int DaysOff, HalfDays Cost, IReadOnlyList<BookingChange> Bookings)
{
    public bool Overlaps(DateOnly from, DateOnly to) => From <= to && from <= To;
}

/// <summary>
/// An entry of the year's calendar file: a run of dates whose bookings each count a whole day, or one date whose booking
/// counts a half day.
/// </summary>
public sealed record CalendarEntry(DateOnly From, DateOnly To, bool Half);
