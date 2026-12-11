using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Wtt.Application.Planning;
using Wtt.Application.Ports;
using Wtt.Application.PublicHolidays;
using Wtt.Domain.Planning;
using Wtt.Domain.Time;
using Wtt.Infrastructure.Diagnostics;
using Wtt.Infrastructure.Storage;
using Wtt.PublicHolidays;

namespace Wtt.Cli;

/// <summary>
/// holidays, import-holidays, plan and calendar. Only holidays sends a request, and only when run by hand; import-holidays
/// replays a saved answer through the same checks, plan applies gestures through the planner as the app does — or, with
/// --dry-run, prints the requests the app would send to show the year — and calendar writes the year's calendar file as
/// the app's «Kalenderdatei» builds it.
/// </summary>
internal static class PlanningCommands
{
    /// <summary>How often plan --suggestions times the suggestions rule, after one run discarded as warm-up.</summary>
    private const int TimedRuns = 100;

    private static readonly TimeSpan SettledPoll = TimeSpan.FromMilliseconds(10);

    public static Task<int> RunAsync(CliOptions options, string? databasePath, TextWriter output, CliEnvironment environment)
    {
        var planning = options.Planning ?? throw new InvalidOperationException("A planning command without its options.");
        return options.Command switch
        {
            CliCommand.Holidays => HolidaysAsync(planning, databasePath, output, environment),
            CliCommand.ImportHolidays => LoadIntoAsync(new PublicHolidayFile(planning.AnswerFile!, environment.Clock), planning, databasePath!, output, environment),
            CliCommand.Calendar => CalendarAsync(planning, databasePath!, output, environment),
            _ when planning.DryRun => DryRunAsync(planning, databasePath!, output, environment),
            _ => PlanAsync(planning, databasePath!, output, environment),
        };
    }

    private static async Task<int> HolidaysAsync(PlanningOptions planning, string? databasePath, TextWriter output, CliEnvironment environment)
    {
        var canton = planning.Canton!.Value;
        if (planning.DryRun)
        {
            await output.WriteLineAsync(OpenHolidaysSource.Describe(canton, planning.Year));
            return 0;
        }

        var source = new OpenHolidaysSource(environment.Clock);
        if (databasePath is not null)
        {
            return await LoadIntoAsync(source, planning, databasePath, output, environment);
        }

        try
        {
            PlanPrinter.PrintPublicHolidays(await source.ReadAsync(canton, planning.Year, CancellationToken.None), output);
            return 0;
        }
        catch (PublicHolidayReadException failure)
        {
            await output.WriteLineAsync($"Not loaded ({PlanPrinter.Code(failure.Reason)}): {failure.Message}");
            return 1;
        }
    }

    /// <summary>Loads through the product's own loader: stored whole, or refused with its reason in the error log beside the data file.</summary>
    private static async Task<int> LoadIntoAsync(IPublicHolidaySource source, PlanningOptions planning, string databasePath, TextWriter output, CliEnvironment environment)
    {
        var database = SqliteDatabase.Open(databasePath, environment.Clock, environment.DataFileBusyTimeout);
        var errors = ErrorLogBeside(databasePath, environment);
        var loader = new PublicHolidayLoader(source, new SqlitePublicHolidayStore(database), errors);
        var load = await loader.LoadAsync(planning.Canton!.Value, planning.Year, CancellationToken.None);
        if (load.Year is { } year)
        {
            PlanPrinter.PrintPublicHolidays(year, output);
            await output.WriteLineAsync($"Stored in '{databasePath}'.");
            return 0;
        }

        await output.WriteLineAsync(
            $"Refused ({PlanPrinter.Code(load.Failure!.Value)}): {load.Reason} What '{databasePath}' holds for CH-{planning.Canton} {planning.Year} is unchanged; the reason is in '{errors.Path}'.");
        return 1;
    }

    private static async Task<int> PlanAsync(PlanningOptions planning, string databasePath, TextWriter output, CliEnvironment environment)
    {
        var (planner, clock) = PlannerOn(databasePath, planning, environment);
        var year = planning.Year;
        try
        {
            if (planning.Settings is not null || planning.CarryOver is not null)
            {
                await SaveMyYearAsync(planner, year, planning, output);
            }

            PlanChange? undo = null;
            foreach (var step in planning.Steps)
            {
                undo = await ApplyAsync(planner, year, step, undo, output);
            }

            await output.WriteLineAsync();
            var days = planning.Days is var (from, to) ? await planner.StatusesAsync(from, to) : null;
            var plan = await planner.GetYearAsync(year);
            PlanPrinter.PrintPlan(plan, await planner.GetSettingsAsync(year), days, output);
            if (planning.Suggestions)
            {
                await output.WriteLineAsync();
                PlanPrinter.PrintSuggestions(plan, output);
                await output.WriteLineAsync(TimeSuggestions(year, clock.GetLocalNow().LocalDate(), await planner.YearFactsAsync(year)));
            }

            return 0;
        }
        catch (PlanRefusedException refusal)
        {
            await output.WriteLineAsync($"Refused ({PlanPrinter.Code(refusal.Refusal)}): {refusal.Message} That request changed nothing.");
            return 1;
        }
    }

    /// <summary>
    /// Each public-holiday request the app would send to show the year, as holidays --dry-run prints it: the app's own
    /// needs and loads over the data file, with a source that only notes the request. The loads run stopped, so each
    /// request ends as one cut short by closing the app — nothing sent, stored or logged.
    /// </summary>
    private static async Task<int> DryRunAsync(PlanningOptions planning, string databasePath, TextWriter output, CliEnvironment environment)
    {
        var database = SqliteDatabase.Open(databasePath, environment.Clock, environment.DataFileBusyTimeout);
        var clock = ClockOf(planning, environment);
        var holidays = new SqlitePublicHolidayStore(database);
        var source = new NotedRequests();
        var errors = ErrorLogBeside(databasePath, environment);
        var loads = new PublicHolidayLoads(new PublicHolidayLoader(source, holidays, errors), holidays, errors, clock, new CancellationToken(canceled: true));
        var needs = new PublicHolidayNeeds(new SqlitePlanStore(database, environment.Clock), loads, new SqliteFactJournal(database), clock);
        try
        {
            foreach (var (canton, year) in await needs.NeedYearAsync(planning.Year))
            {
                while ((await loads.StateOfAsync(canton, year)).Status == LoadStatus.Loading)
                {
                    await Task.Delay(SettledPoll);
                }
            }
        }
        catch (PlanRefusedException refusal)
        {
            await output.WriteLineAsync($"Refused ({PlanPrinter.Code(refusal.Refusal)}): {refusal.Message} No request would be sent.");
            return 1;
        }

        var requests = source.Requested.OrderBy(request => request.Year).ThenBy(request => request.Canton).ToList();
        await output.WriteLineAsync(
            $"Showing {planning.Year} on {clock.GetLocalNow().LocalDate():yyyy-MM-dd}, the app would send {requests.Count} public-holiday request(s); none was sent.");
        foreach (var (canton, year) in requests)
        {
            await output.WriteLineAsync();
            await output.WriteLineAsync(OpenHolidaysSource.Describe(canton, year));
        }

        return 0;
    }

    /// <summary>
    /// Writes the year's calendar file as UTF-8 without a byte-order mark, exactly as the planner built it; a year without a
    /// booking that counts writes nothing.
    /// </summary>
    private static async Task<int> CalendarAsync(PlanningOptions planning, string databasePath, TextWriter output, CliEnvironment environment)
    {
        var (planner, _) = PlannerOn(databasePath, planning, environment);
        var year = planning.Year;
        CalendarFile file;
        try
        {
            file = await planner.CalendarAsync(year, HostTexts.Calendar(year));
        }
        catch (PlanRefusedException refusal)
        {
            await output.WriteLineAsync($"Refused ({PlanPrinter.Code(refusal.Refusal)}): {refusal.Message} No file was written.");
            return 1;
        }

        if (file.Entries.Count == 0)
        {
            await output.WriteLineAsync($"No booking counts in {year}: no calendar file written.");
            return 0;
        }

        var path = Path.GetFullPath(planning.OutFile!);
        try
        {
            await File.WriteAllTextAsync(path, file.Text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            await output.WriteLineAsync($"Not written: {failure.Message}");
            return 1;
        }

        await output.WriteLineAsync($"Calendar {year}: {file.Entries.Count} entries written to '{path}'.");
        PlanPrinter.PrintCalendarEntries(file.Entries, output);
        return 0;
    }

    /// <summary>
    /// The planner over the data file as the app has it, with the date given as today; it never requests public holidays.
    /// </summary>
    private static (HolidayPlanner Planner, TimeProvider Clock) PlannerOn(string databasePath, PlanningOptions planning, CliEnvironment environment)
    {
        var database = SqliteDatabase.Open(databasePath, environment.Clock, environment.DataFileBusyTimeout);
        var clock = ClockOf(planning, environment);
        var holidays = new SqlitePublicHolidayStore(database);
        var errors = ErrorLogBeside(databasePath, environment);
        var loads = new PublicHolidayLoads(new PublicHolidayLoader(new NoRequests(), holidays, errors), holidays, errors, clock, CancellationToken.None);
        var planner = new HolidayPlanner(new SqlitePlanStore(database, environment.Clock), holidays, loads, new SqliteFactJournal(database), new PlanRules(), clock);
        return (planner, clock);
    }

    /// <summary>
    /// Saves «Mein Jahr» as the app's form does, whole: the settings given — else those in force on 1 January — with the
    /// carry-over given, else the number already typed for the year.
    /// </summary>
    private static async Task SaveMyYearAsync(IHolidayPlanner planner, int year, PlanningOptions planning, TextWriter output)
    {
        var current = await planner.GetSettingsAsync(year);
        var settings = planning.Settings ?? new SettingsInput(current.Pensum, current.MondayToFriday, current.YearlyDays, current.Canton, CarryOver: null);
        var input = settings with { CarryOver = planning.CarryOver is { } choice ? choice.Typed : current.CarryOver.Typed };
        await planner.SaveSettingsAsync(year, input);
        var carryOver = planning.CarryOver switch
        {
            null => string.Empty,
            { Typed: { } typed } => $", carry-over {typed} typed",
            _ => ", carry-over proposed",
        };
        await output.WriteLineAsync($"Saved Mein Jahr for {year}{carryOver}.");
    }

    /// <summary>The suggestions rule alone under a stopwatch: one run discarded as warm-up, then <see cref="TimedRuns"/> runs.</summary>
    private static string TimeSuggestions(int year, DateOnly today, PlanFacts facts)
    {
        var rules = new PlanRules();
        rules.Suggestions(year, today, facts);
        var times = new double[TimedRuns];
        for (var run = 0; run < TimedRuns; run++)
        {
            var started = Stopwatch.GetTimestamp();
            rules.Suggestions(year, today, facts);
            times[run] = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        }

#if DEBUG
        const string build = "Debug build; measure with a Release build";
#else
        const string build = "Release build";
#endif
        return string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"Suggestions rule: {TimedRuns} runs after one warm-up, mean {times.Average():0.00} ms, max {times.Max():0.00} ms ({build}).");
    }

    /// <returns>The request that reverses the step, or null when nothing is left to undo.</returns>
    private static async Task<PlanChange?> ApplyAsync(IHolidayPlanner planner, int year, PlanStep step, PlanChange? undo, TextWriter output)
    {
        switch (step)
        {
            case DragStep drag:
                var dragged = await planner.DragAsync(year, drag.Anchor, drag.To, drag.Layer);
                await output.WriteLineAsync($"{Gesture("drag", drag.Layer)} {drag.Anchor:yyyy-MM-dd}..{drag.To:yyyy-MM-dd}: {PlanPrinter.Describe(dragged)}");
                return dragged.Reverse;
            case ClickStep click:
                var clicked = await planner.ClickAsync(year, click.Date, click.Layer);
                await output.WriteLineAsync($"{Gesture("click", click.Layer)} {click.Date:yyyy-MM-dd}: {PlanPrinter.Describe(clicked)}");
                return clicked.Reverse;
            case BookSuggestionStep suggestion:
                var booked = await planner.BookSuggestionAsync(year, suggestion.From, suggestion.To);
                await output.WriteLineAsync($"book suggestion {suggestion.From:yyyy-MM-dd}..{suggestion.To:yyyy-MM-dd}: {PlanPrinter.Describe(booked)}");
                return booked.Reverse;
            case TickStep tick:
                var share = tick.Share ?? await SmallestOfferedShareAsync(planner, year, tick.Date);
                var ticked = await planner.TickAsync(year, tick.Date, share, tick.Ticked);
                await output.WriteLineAsync($"{(tick.Ticked ? "tick" : "untick")} {tick.Date:yyyy-MM-dd} {PlanPrinter.ShareText(share)}: {PlanPrinter.Describe(ticked)}");
                return ticked.Reverse;
            default:
                if (undo is null)
                {
                    await output.WriteLineAsync("undo: nothing to undo.");
                    return null;
                }

                await planner.RestoreAsync(year, undo);
                await output.WriteLineAsync($"undo: {undo.Bookings.Count} booking(s), {undo.Ticks.Count} tick(s) and {undo.EmployerDays.Count} Brückentag(e) restored.");
                return null;
        }
    }

    private static string Gesture(string name, PlanLayer layer) => layer == PlanLayer.EmployerDays ? $"employer-{name}" : name;

    /// <summary>The share of the date's offered entry a click would tick — the smaller — or whole where none is offered, which the planner refuses.</summary>
    private static async Task<DayPart> SmallestOfferedShareAsync(IHolidayPlanner planner, int year, DateOnly date) =>
        (await planner.GetSettingsAsync(year)).Offered
            .Where(offered => offered.Entry.Date == date)
            .Select(offered => offered.Entry.Share)
            .DefaultIfEmpty(DayPart.Whole)
            .Min();

    private static TimeProvider ClockOf(PlanningOptions planning, CliEnvironment environment) =>
        planning.Today is { } today ? new TodayClock(today, environment.Clock.LocalTimeZone) : environment.Clock;

    private static ErrorLog ErrorLogBeside(string databasePath, CliEnvironment environment) =>
        new(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(databasePath))!, ErrorLog.FileName), "wtt-cli", environment.Clock);

    /// <summary>The date given as today, at noon in this machine's time zone.</summary>
    private sealed class TodayClock(DateOnly today, TimeZoneInfo zone) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => zone;

        public override DateTimeOffset GetUtcNow()
        {
            var noon = today.ToDateTime(new TimeOnly(12, 0));
            return new DateTimeOffset(noon, zone.GetUtcOffset(noon)).ToUniversalTime();
        }
    }

    /// <summary>plan reads what is stored and never requests: holidays and import-holidays load.</summary>
    private sealed class NoRequests : IPublicHolidaySource
    {
        public HolidaySource Source => OpenHolidays.Source;

        public Task<PublicHolidayYear> ReadAsync(Canton canton, int year, CancellationToken cancel) =>
            throw new InvalidOperationException("plan never requests public holidays; load them with holidays or import-holidays.");
    }

    /// <summary>plan --dry-run: notes each request and sends none; the loads asking run stopped, so none is waited for.</summary>
    private sealed class NotedRequests : IPublicHolidaySource
    {
        private readonly ConcurrentQueue<(Canton Canton, int Year)> requested = new();

        public HolidaySource Source => OpenHolidays.Source;

        public IEnumerable<(Canton Canton, int Year)> Requested => requested;

        public Task<PublicHolidayYear> ReadAsync(Canton canton, int year, CancellationToken cancel)
        {
            requested.Enqueue((canton, year));
            cancel.ThrowIfCancellationRequested();
            throw new InvalidOperationException("plan --dry-run sends no request: its loads run stopped.");
        }
    }
}
