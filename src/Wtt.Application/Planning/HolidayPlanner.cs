using Wtt.Application.Ports;
using Wtt.Application.PublicHolidays;
using Wtt.Domain.Planning;
using Wtt.Domain.Time;

namespace Wtt.Application.Planning;

/// <summary>The year planner: every request reads the plan, lets the domain decide and answers with what it derived.</summary>
public interface IHolidayPlanner
{
    Task<YearPlan> GetYearAsync(int year);

    Task<DragPreview> PreviewAsync(int year, DateOnly anchor, DateOnly to, PlanLayer layer);

    Task<PlanEdit> DragAsync(int year, DateOnly anchor, DateOnly to, PlanLayer layer);

    Task<PlanEdit> ClickAsync(int year, DateOnly date, PlanLayer layer);

    /// <summary>Ticks or unticks the date's offered public-holiday entry of the share — «Mein Jahr»'s tick box.</summary>
    Task<PlanEdit> TickAsync(int year, DateOnly date, DayPart share, bool ticked);

    /// <summary>Writes the reversing request of the last edit exactly as it came back.</summary>
    Task<YearPlan> RestoreAsync(int year, PlanChange reverse);

    /// <summary>Books the year's suggestion running exactly from <paramref name="from"/> to <paramref name="to"/>.</summary>
    /// <exception cref="PlanRefusedException">No suggestion of the year runs so any more: <see cref="PlanRefusal.SuggestionGone"/>.</exception>
    Task<PlanEdit> BookSuggestionAsync(int year, DateOnly from, DateOnly to);

    /// <summary>The year's calendar entries and their iCalendar text; the host writes it.</summary>
    Task<CalendarFile> CalendarAsync(int year, CalendarTexts texts);

    Task<SettingsView> GetSettingsAsync(int year);

    Task<SettingsView> SaveSettingsAsync(int year, SettingsInput input);

    /// <summary>One request for the public holidays of the canton in force on the year's 1 January.</summary>
    Task<LoadState> ReloadAsync(int year);

    Task<IReadOnlyList<DayStatus>> StatusesAsync(DateOnly from, DateOnly to);
}

/// <exception cref="PlanRefusedException">A request outside what the planner takes; nothing was changed.</exception>
public sealed class HolidayPlanner(
    IPlanStore plans,
    IPublicHolidayStore holidays,
    IPublicHolidayLoads loads,
    IFactJournal journal,
    IPlanRules rules,
    TimeProvider clock) : IHolidayPlanner
{
    private const int MaxRestoredDays = 366;
    private static readonly HalfDays MaxYearlyDays = new(366 * 2);

    public async Task<YearPlan> GetYearAsync(int year)
    {
        var view = await ViewOfAsync(year);
        return await YearAsync(view, await YearFactsAsync(year));
    }

    public async Task<DragPreview> PreviewAsync(int year, DateOnly anchor, DateOnly to, PlanLayer layer)
    {
        var view = await ViewOfAsync(year);
        RequireInYear(year, anchor, to);
        var facts = await YearFactsAsync(year);
        var change = rules.Drag(facts, anchor, to, layer);
        var after = facts.With(change);
        return new DragPreview(
            rules.ModeOf(facts, anchor, layer),
            [.. change.Bookings.Select(booking => new PreviewDay(booking.Date, booking.After))],
            [.. change.EmployerDays.Select(employerDay => new PreviewEmployerDay(employerDay.Date, employerDay.After))],
            rules.CountsOf(year, view.Today, after),
            Used(year, view.Today, after) - Used(year, view.Today, facts));
    }

    public async Task<PlanEdit> DragAsync(int year, DateOnly anchor, DateOnly to, PlanLayer layer)
    {
        var view = await ViewOfAsync(year);
        RequireInYear(year, anchor, to);
        var facts = await YearFactsAsync(year);
        var change = rules.Drag(facts, anchor, to, layer);
        var kind = change.IsEmpty ? EditKind.Nothing
            : rules.ModeOf(facts, anchor, layer) == DragMode.Erase ? EditKind.Removed
            : layer == PlanLayer.EmployerDays ? EditKind.Set
            : EditKind.Booked;
        return await EditAsync(view, facts, change, kind);
    }

    public async Task<PlanEdit> ClickAsync(int year, DateOnly date, PlanLayer layer)
    {
        var view = await ViewOfAsync(year);
        RequireInYear(year, date);
        var facts = await YearFactsAsync(year);
        var change = rules.Click(facts, date, layer);
        return await EditAsync(view, facts, change, KindOf(change));
    }

    public async Task<PlanEdit> TickAsync(int year, DateOnly date, DayPart share, bool ticked)
    {
        var view = await ViewOfAsync(year);
        RequireInYear(year, date);
        var facts = await YearFactsAsync(year);
        var tick = new HolidayTick(date, share);
        RequireOffered(facts, tick);
        var change = rules.Tick(facts, tick, ticked);
        return await EditAsync(view, facts, change, KindOf(change));
    }

    public async Task<YearPlan> RestoreAsync(int year, PlanChange reverse)
    {
        var view = await ViewOfAsync(year);
        var bookingDates = reverse.Bookings.Select(booking => booking.Date).ToList();
        var ticks = reverse.Ticks.Select(change => change.Tick).ToList();
        var employerDates = reverse.EmployerDays.Select(employerDay => employerDay.Date).ToList();
        if (!AtMostOnceEach(bookingDates) || !AtMostOnceEach(ticks) || !AtMostOnceEach(employerDates))
        {
            throw new PlanRefusedException(
                PlanRefusal.ValueOutOfRange,
                $"A restore holds each booking, tick and Brückentag at most once and at most {MaxRestoredDays} days of each.");
        }

        if (reverse.EmployerDays.Any(employerDay => employerDay.After is not null && !employerDay.Date.IsMondayToFriday()))
        {
            throw new PlanRefusedException(PlanRefusal.ValueOutOfRange, "A Brückentag lies on Monday to Friday only.");
        }

        RequireInYear(year, [.. bookingDates, .. ticks.Select(tick => tick.Date), .. employerDates]);
        var facts = await YearFactsAsync(year);
        foreach (var tick in ticks)
        {
            RequireOffered(facts, tick);
        }

        await plans.ApplyAsync(reverse);
        return await YearAsync(view, facts.With(reverse));
    }

    public async Task<PlanEdit> BookSuggestionAsync(int year, DateOnly from, DateOnly to)
    {
        var view = await ViewOfAsync(year);
        RequireInYear(year, from, to);
        var facts = await YearFactsAsync(year);
        var suggestion = rules.Suggestions(year, view.Today, facts).FirstOrDefault(candidate => candidate.From == from && candidate.To == to)
            ?? throw new PlanRefusedException(PlanRefusal.SuggestionGone, $"{from:yyyy-MM-dd} to {to:yyyy-MM-dd} is not among the suggestions of {year} any more.");
        return await EditAsync(view, facts, rules.Book(facts, suggestion), EditKind.Booked);
    }

    public async Task<CalendarFile> CalendarAsync(int year, CalendarTexts texts)
    {
        await ViewOfAsync(year);
        var entries = rules.CalendarEntries(year, await YearFactsAsync(year));
        return new CalendarFile(year, entries, HolidayCalendar.Text(year, entries, texts, clock.GetUtcNow()));
    }

    public async Task<SettingsView> GetSettingsAsync(int year)
    {
        await ViewOfAsync(year);
        var facts = await YearFactsAsync(year);
        var settings = facts.Settings.InForceOn(PlanSettings.StartOf(year));
        var offered = DatesOf(year)
            .SelectMany(date => rules.StatusOn(date, facts).Off.PublicHolidays)
            .Where(onDay => onDay.Entry.Offered)
            .Select(onDay => new OfferedHoliday(onDay.Entry, onDay.Ticked))
            .ToList();
        return new SettingsView(
            year,
            settings.Pensum,
            settings.MondayToFriday,
            settings.YearlyDays,
            settings.PrefilledYearlyDays,
            settings.Canton,
            CarryOverOf(year, facts),
            offered,
            await LoadStateAsync(year, facts),
            loads.Source);
    }

    public async Task<SettingsView> SaveSettingsAsync(int year, SettingsInput input)
    {
        await ViewOfAsync(year);
        RequireTakeable(input);
        var saved = new PlanSettings(PlanSettings.StartOf(year), input.Pensum, input.MondayToFriday, input.YearlyDays, input.Canton);
        var inputs = await plans.ReadAsync(saved.ValidFrom, DateOnly.MaxValue);
        var facts = new PlanFacts(new SettingsBook(inputs.Settings), [], inputs.Plan, inputs.CarryOverNumbers);
        await plans.SaveSettingsAsync(saved, rules.TicksClearedBy(facts, saved), new CarryOverInput(year, input.CarryOver));
        return await GetSettingsAsync(year);
    }

    public async Task<LoadState> ReloadAsync(int year)
    {
        await ViewOfAsync(year);
        var start = PlanSettings.StartOf(year);
        var canton = new SettingsBook((await plans.ReadAsync(start, start)).Settings).InForceOn(start).Canton
            ?? throw new PlanRefusedException(PlanRefusal.NoCanton, "No canton is chosen: there are no public holidays to load.");
        var state = await loads.ReloadAsync(canton, year);
        return state.Status == LoadStatus.OutOfRange
            ? throw new PlanRefusedException(PlanRefusal.YearOutOfRange, $"Public holidays are loaded for last, this and next year only, not for {year}.")
            : state;
    }

    public async Task<IReadOnlyList<DayStatus>> StatusesAsync(DateOnly from, DateOnly to)
    {
        var facts = await FactsAsync(from, to);
        var statuses = new List<DayStatus>();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            statuses.Add(rules.StatusOn(date, facts));
        }

        return statuses;
    }

    /// <summary>
    /// What the year's answers are derived from: the settings, every plan input from the first year holding a booking or a
    /// typed carry-over number on, and the public-holiday years stored for them.
    /// </summary>
    public async Task<PlanFacts> YearFactsAsync(int year)
    {
        var start = PlanSettings.StartOf(year);
        var from = await plans.FirstEntryYearAsync() is { } first && first < year ? PlanSettings.StartOf(first) : start;
        return await FactsAsync(from, new DateOnly(year, 12, 31));
    }

    private static EditKind KindOf(PlanChange change) => change switch
    {
        { Ticks: [var tick] } => tick.After ? EditKind.Ticked : EditKind.Unticked,
        { Bookings: [{ After: DayPart.Whole }] } => EditKind.BookedWhole,
        { Bookings: [{ After: DayPart.Half }] } => EditKind.BookedHalf,
        { Bookings: [{ After: null }] } => EditKind.Removed,
        { EmployerDays: [{ After: DayPart.Whole }] } => EditKind.SetWhole,
        { EmployerDays: [{ After: DayPart.Half }] } => EditKind.SetHalf,
        { EmployerDays: [{ After: null }] } => EditKind.Removed,
        _ => EditKind.Nothing,
    };

    private static bool AtMostOnceEach<T>(IReadOnlyCollection<T> items) => items.Count <= MaxRestoredDays && items.Distinct().Count() == items.Count;

    private static void RequireInYear(int year, params DateOnly[] dates)
    {
        foreach (var date in dates)
        {
            if (date.Year != year)
            {
                throw new PlanRefusedException(PlanRefusal.DateNotInYear, $"{date:yyyy-MM-dd} is not in {year}.");
            }
        }
    }

    private static void RequireTakeable(SettingsInput input)
    {
        if (input.Pensum is < PlanSettings.MinPensum or > PlanSettings.MaxPensum)
        {
            throw new PlanRefusedException(PlanRefusal.ValueOutOfRange, $"The Pensum lies between {PlanSettings.MinPensum} and {PlanSettings.MaxPensum} %.");
        }

        if (input.YearlyDays is { } days && (days < HalfDays.Zero || days > MaxYearlyDays))
        {
            throw new PlanRefusedException(PlanRefusal.ValueOutOfRange, $"Yearly holiday days lie between 0 and {MaxYearlyDays}.");
        }

        if (input.MondayToFriday.Count != 5 || input.MondayToFriday.Any(share => share is not (WorkShare.Whole or WorkShare.None)))
        {
            throw new PlanRefusedException(PlanRefusal.ValueOutOfRange, "Each weekday Monday to Friday is working or free.");
        }

        if (input.CarryOver is { } carryOver && (carryOver > CarryOverNumber.Max || carryOver < HalfDays.Zero - CarryOverNumber.Max))
        {
            throw new PlanRefusedException(
                PlanRefusal.ValueOutOfRange,
                $"A typed carry-over lies between -{CarryOverNumber.MaxDays} and {CarryOverNumber.MaxDays} days.");
        }
    }

    private static void RequireOffered(PlanFacts facts, HolidayTick tick)
    {
        if (!facts.HolidaysOn(tick.Date).Any(entry => entry.Offered && entry.Tick == tick))
        {
            throw new PlanRefusedException(
                PlanRefusal.NotOptionalHoliday,
                $"{tick.Date:yyyy-MM-dd} has no {(tick.Share == DayPart.Half ? "half" : "whole")}-day public holiday that does not count by itself, to tick.");
        }
    }

    private static IEnumerable<DateOnly> DatesOf(int year)
    {
        var start = PlanSettings.StartOf(year);
        return Enumerable.Range(0, start.AddYears(1).DayNumber - start.DayNumber).Select(start.AddDays);
    }

    /// <summary>The number typed for the year, and the proposal that applies where none is: the carry-over with that number left out.</summary>
    private CarryOverSetting CarryOverOf(int year, PlanFacts facts)
    {
        var untyped = new PlanFacts(facts.Settings, facts.PublicHolidays, facts.Plan, [.. facts.CarryOverNumbers.Where(number => number.Year != year)]);
        var proposal = rules.CarryInto(year, untyped);
        return new CarryOverSetting(facts.TypedCarryOverInto(year), proposal.Amount, proposal.Provisional);
    }

    private async Task<PlanEdit> EditAsync(PlannerView view, PlanFacts before, PlanChange change, EditKind kind)
    {
        if (!change.IsEmpty)
        {
            await plans.ApplyAsync(change);
        }

        var after = before.With(change);
        var dates = change.Bookings.Select(booking => booking.Date)
            .Concat(change.Ticks.Select(tick => tick.Date))
            .Concat(change.EmployerDays.Select(employerDay => employerDay.Date))
            .Order()
            .ToList();
        return new PlanEdit(
            kind,
            dates.Count > 0 ? dates[0] : null,
            dates.Count > 0 ? dates[^1] : null,
            Used(view.Year, view.Today, after) - Used(view.Year, view.Today, before),
            change.Inverse(),
            await YearAsync(view, after));
    }

    private HalfDays Used(int year, DateOnly today, PlanFacts facts)
    {
        var counts = rules.CountsOf(year, today, facts);
        return counts.Taken + counts.Planned;
    }

    private async Task<YearPlan> YearAsync(PlannerView view, PlanFacts facts)
    {
        var months = new List<MonthPlan>();
        for (var month = 1; month <= 12; month++)
        {
            var days = new List<DayPlan>();
            for (var date = new DateOnly(view.Year, month, 1); date.Month == month; date = date.AddDays(1))
            {
                days.Add(new DayPlan(
                    rules.StatusOn(date, facts),
                    Past: date < view.Today,
                    Today: date == view.Today,
                    OnClick: KindOf(rules.Click(facts, date, PlanLayer.Bookings)),
                    OnEmployerClick: KindOf(rules.Click(facts, date, PlanLayer.EmployerDays))));
            }

            months.Add(new MonthPlan(month, days));
        }

        return new YearPlan(
            view.Year,
            view.Switch.Before(view.Year),
            view.Switch.After(view.Year),
            view.Today,
            await plans.LayoutAsync(),
            rules.CountsOf(view.Year, view.Today, facts),
            rules.CarryInto(view.Year, facts),
            await LoadStateAsync(view.Year, facts),
            months,
            rules.Suggestions(view.Year, view.Today, facts));
    }

    /// <summary>
    /// The state of the year's public holidays — loading, too, while the year before's are, since its carry-over proposal
    /// reads them: whoever shows the year asks again until both have settled.
    /// </summary>
    private async Task<LoadState> LoadStateAsync(int year, PlanFacts facts)
    {
        var state = CantonOn(year, facts) is { } canton ? await loads.StateOfAsync(canton, year) : LoadState.NoCanton;
        if (state.Status != LoadStatus.Loading
            && CantonOn(year - 1, facts) is { } cantonBefore
            && (await loads.StateOfAsync(cantonBefore, year - 1)).Status == LoadStatus.Loading)
        {
            return LoadState.Loading;
        }

        return state;
    }

    private static Canton? CantonOn(int year, PlanFacts facts) => facts.Settings.InForceOn(PlanSettings.StartOf(year)).Canton;

    /// <summary>Today and the years the switch reaches; refuses a year outside them.</summary>
    private async Task<PlannerView> ViewOfAsync(int year)
    {
        var today = clock.GetLocalNow().LocalDate();
        var oldest = await journal.EarliestAsync();
        var range = YearSwitch.For(today, oldest?.LocalDate());
        return range.Reaches(year)
            ? new PlannerView(year, today, range)
            : throw new PlanRefusedException(PlanRefusal.YearOutOfRange, $"The planner shows {range.First} to {range.Last}, not {year}.");
    }

    /// <summary>The facts of the dates and of their neighbours, which the Tipp looks at.</summary>
    private async Task<PlanFacts> FactsAsync(DateOnly from, DateOnly to)
    {
        var first = from.AddDays(-1);
        var last = to.AddDays(1);
        var inputs = await plans.ReadAsync(first, last);
        var settings = new SettingsBook(inputs.Settings);
        var years = new List<PublicHolidayYear>();
        foreach (var (canton, year) in settings.CantonYears(first, last))
        {
            if (await holidays.FindAsync(canton, year) is { } found)
            {
                years.Add(found);
            }
        }

        return new PlanFacts(settings, years, inputs.Plan, inputs.CarryOverNumbers);
    }

    private sealed record PlannerView(int Year, DateOnly Today, YearSwitch Switch);
}
