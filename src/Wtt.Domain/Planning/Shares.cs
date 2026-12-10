namespace Wtt.Domain.Planning;

/// <summary>How much of a date is work, in half days.</summary>
public enum WorkShare
{
    None = 0,
    Half = 1,
    Whole = 2,
}

/// <summary>A whole or a half day: what a booking holds and what a public holiday takes.</summary>
public enum DayPart
{
    Half = 1,
    Whole = 2,
}

public static class Shares
{
    public static HalfDays Amount(this WorkShare share) => new((int)share);

    public static HalfDays Amount(this DayPart part) => new((int)part);

    /// <summary>The share left of <paramref name="share"/> once <paramref name="taken"/> is off it, never below none.</summary>
    public static WorkShare Less(this WorkShare share, WorkShare taken) => (WorkShare)Math.Max(0, (int)share - (int)taken);

    /// <summary>Both shares together, never above a whole: a half and a half add up to a whole.</summary>
    public static WorkShare Plus(this WorkShare share, WorkShare more) => (WorkShare)Math.Min((int)WorkShare.Whole, (int)share + (int)more);

    public static bool IsMondayToFriday(this DateOnly date) => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    public static WorkShare AsShare(this DayPart part) => (WorkShare)(int)part;
}
