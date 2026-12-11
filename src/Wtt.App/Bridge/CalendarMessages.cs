namespace Wtt.App.Bridge;

/// <summary>
/// What «Kalenderdatei» did: saved the file where the person chose, nothing because the person cancelled the dialog, or
/// nothing because no booking of the year counts — then no dialog opened.
/// </summary>
public enum CalendarOutcome
{
    Saved,
    Cancelled,
    Empty,
}

/// <summary>Saves the year's booked holidays as a calendar file; the host builds its content and asks where to save it.</summary>
public sealed record CalendarRequest(int Year);

/// <summary>
/// The outcome, the number of entries the file holds — or would have held — and, once saved, the file's name without
/// its folder.
/// </summary>
public sealed record CalendarView(CalendarOutcome Outcome, int Entries, string? FileName);
