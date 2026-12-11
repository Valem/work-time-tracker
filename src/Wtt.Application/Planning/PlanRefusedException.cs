namespace Wtt.Application.Planning;

public enum PlanRefusal
{
    /// <summary>The year lies outside the switch, or a reload outside last year to the year after next.</summary>
    YearOutOfRange,

    /// <summary>A date the gesture names is not in the year it names.</summary>
    DateNotInYear,

    /// <summary>A tick on a date without an offered public holiday.</summary>
    NotOptionalHoliday,

    /// <summary>A reload while no canton is chosen.</summary>
    NoCanton,

    /// <summary>
    /// A Pensum, yearly days, weekday share or typed carry-over outside what «Mein Jahr» takes; a restore of too many dates,
    /// of one twice, or setting a Brückentag on a Saturday or Sunday.
    /// </summary>
    ValueOutOfRange,

    /// <summary>The stretch to book is not among the year's suggestions any more.</summary>
    SuggestionGone,
}

/// <summary>The planner refused a request and changed nothing.</summary>
public sealed class PlanRefusedException(PlanRefusal refusal, string message) : Exception(message)
{
    public PlanRefusal Refusal { get; } = refusal;
}
