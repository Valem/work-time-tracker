namespace Wtt.Domain.Planning;

/// <summary>
/// The planning rules: every date's status, a year's counts, carry-over, suggestions and calendar entries, and what each
/// gesture changes. Pure.
/// </summary>
public interface IPlanRules
{
    DayStatus StatusOn(DateOnly date, PlanFacts facts);

    YearLedger CountsOf(int year, DateOnly today, PlanFacts facts);

    DragMode ModeOf(PlanFacts facts, DateOnly anchor, PlanLayer layer);

    PlanChange Drag(PlanFacts facts, DateOnly anchor, DateOnly to, PlanLayer layer);

    /// <summary>Cycles a date's booking or Brückentag, as the layer names; never ticks.</summary>
    PlanChange Click(PlanFacts facts, DateOnly date, PlanLayer layer);

    /// <summary>Ticks or unticks the offered public-holiday entry the tick names; changes nothing where none is offered.</summary>
    PlanChange Tick(PlanFacts facts, HolidayTick tick, bool ticked);

    /// <summary>The ticks that saving <paramref name="saved"/> clears.</summary>
    PlanChange TicksClearedBy(PlanFacts facts, PlanSettings saved);

    /// <summary>The days carried into the year: typed, else proposed from last year's left.</summary>
    CarryOver CarryInto(int year, PlanFacts facts);

    /// <summary>The year's separate stretches from today on, best first.</summary>
    IReadOnlyList<Suggestion> Suggestions(int year, DateOnly today, PlanFacts facts);

    /// <summary>Books the suggestion's dates as a drag in book mode does.</summary>
    PlanChange Book(PlanFacts facts, Suggestion suggestion);

    IReadOnlyList<CalendarEntry> CalendarEntries(int year, PlanFacts facts);
}
