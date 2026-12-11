namespace Wtt.Domain.Planning;

/// <summary>
/// The years the planner shows: from last year — or the oldest kept fact's year, if earlier — to the year after next.
/// Public holidays are requested up to the same year, so every year shown can have them and no year beyond is asked for.
/// </summary>
public sealed record YearSwitch(int First, int Last)
{
    /// <summary>How many years after this one the planner shows and public holidays are requested for.</summary>
    public const int YearsAhead = 2;

    public static YearSwitch For(DateOnly today, DateOnly? oldestFact) =>
        new(Math.Min(today.Year - 1, oldestFact?.Year ?? int.MaxValue), LastFor(today));

    /// <summary>The last year shown and requested on <paramref name="today"/>.</summary>
    public static int LastFor(DateOnly today) => today.Year + YearsAhead;

    public bool Reaches(int year) => year >= First && year <= Last;

    public int? Before(int year) => year > First ? year - 1 : null;

    public int? After(int year) => year < Last ? year + 1 : null;
}
