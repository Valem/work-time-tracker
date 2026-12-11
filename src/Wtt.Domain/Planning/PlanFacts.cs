namespace Wtt.Domain.Planning;

/// <summary>
/// What a date's status is derived from: the settings saved, the public-holiday years stored, the person's plan and the
/// carry-over numbers they typed.
/// </summary>
public sealed class PlanFacts
{
    private readonly Dictionary<(Canton, int), PublicHolidayYear> byCantonYear;
    private readonly Dictionary<int, HalfDays> typedByYear;

    public PlanFacts(SettingsBook settings, IReadOnlyList<PublicHolidayYear> publicHolidays, HolidayPlan plan, IReadOnlyList<CarryOverNumber> carryOverNumbers)
    {
        Settings = settings;
        PublicHolidays = publicHolidays;
        Plan = plan;
        CarryOverNumbers = carryOverNumbers;
        byCantonYear = publicHolidays
            .GroupBy(year => (year.Canton, year.Year))
            .ToDictionary(group => group.Key, group => group.Last());
        typedByYear = carryOverNumbers
            .GroupBy(number => number.Year)
            .ToDictionary(group => group.Key, group => group.Last().Amount);
    }

    public SettingsBook Settings { get; }

    public IReadOnlyList<PublicHolidayYear> PublicHolidays { get; }

    public HolidayPlan Plan { get; }

    public IReadOnlyList<CarryOverNumber> CarryOverNumbers { get; }

    /// <summary>The public holidays on the date in the canton in force then; none without a canton or a stored year.</summary>
    public IReadOnlyList<PublicHolidayEntry> HolidaysOn(DateOnly date) =>
        Settings.InForceOn(date).Canton is { } canton && byCantonYear.TryGetValue((canton, date.Year), out var year)
            ? year.On(date)
            : [];

    public bool HasPublicHolidays(Canton canton, int year) => byCantonYear.ContainsKey((canton, year));

    /// <summary>The carry-over typed for the year, or null where the proposal applies.</summary>
    public HalfDays? TypedCarryOverInto(int year) => typedByYear.TryGetValue(year, out var amount) ? amount : null;

    /// <summary>The earliest year holding a booking or a typed carry-over number; null where none does.</summary>
    public int? FirstEntryYear =>
        Plan.Bookings.Keys.Select(date => date.Year).Concat(typedByYear.Keys).Select(year => (int?)year).Min();

    public PlanFacts With(PlanChange change) => new(Settings, PublicHolidays, Plan.With(change), CarryOverNumbers);
}
