namespace Wtt.Domain.Planning;

public sealed class PlanRules : IPlanRules
{
    private static readonly HalfDays WholeDay = DayPart.Whole.Amount();
    private static readonly HalfDays HalfDay = DayPart.Half.Amount();

    public DayStatus StatusOn(DateOnly date, PlanFacts facts)
    {
        var day = Day(date, facts);
        var booking = facts.Plan.BookingOn(date);
        return new DayStatus(date, day.Kind, day.Weekday, day.Share, booking, Counted(booking, day.Share), IsTip(day, booking, facts), day.Off);
    }

    /// <summary>
    /// Yearly days in force on 1 January, the carry-over into the year, the counted days before today and from today on,
    /// and what is left of yearly and carried over.
    /// </summary>
    public YearLedger CountsOf(int year, DateOnly today, PlanFacts facts)
    {
        var yearly = YearlyDays(year, facts);
        var carriedOver = CarryInto(year, facts).Amount;
        var taken = HalfDays.Zero;
        var planned = HalfDays.Zero;
        foreach (var (date, booking) in BookingsOf(year, facts))
        {
            var counted = Counted(booking, Day(date, facts).Share);
            if (date < today)
            {
                taken += counted;
            }
            else
            {
                planned += counted;
            }
        }

        return new YearLedger(yearly, carriedOver, taken, planned, yearly + carriedOver - taken - planned);
    }

    /// <summary>
    /// The number typed for the year; else last year's left — its own carry-over included — never below 0; nothing where no
    /// earlier year holds a booking or a typed number. A proposal is provisional while last year holds a booking and the
    /// public holidays of the canton in force on its 1 January are not stored, or while last year's own is.
    /// </summary>
    public CarryOver CarryInto(int year, PlanFacts facts)
    {
        if (facts.FirstEntryYear is not { } first || first >= year)
        {
            return Typed(year, facts) ?? CarryOver.Nothing;
        }

        var carry = Typed(first, facts) ?? CarryOver.Nothing;
        for (var into = first + 1; into <= year; into++)
        {
            carry = Typed(into, facts) ?? Proposal(into - 1, carry, facts);
        }

        return carry;
    }

    /// <summary>
    /// Candidates run from the first date of one off block to the last date of the same or a later one, within the year and
    /// from today on; each holds a public holiday that counts or a Brückentag on a working weekday and costs at least half a
    /// day and at most the year's left. Ranked by days per cost, then the earlier start, then the lower cost; a candidate
    /// overlapping one already taken is dropped.
    /// </summary>
    public IReadOnlyList<Suggestion> Suggestions(int year, DateOnly today, PlanFacts facts)
    {
        var start = PlanSettings.StartOf(year);
        var first = today > start ? today : start;
        var last = new DateOnly(year, 12, 31);
        if (first > last)
        {
            return [];
        }

        var left = CountsOf(year, today, facts).Left;
        var stretch = Stretch.Of(first, last, facts);
        var candidates = stretch.Candidates(left);
        candidates.Sort(Candidate.Rank);

        var taken = new List<Candidate>();
        foreach (var candidate in candidates)
        {
            if (!taken.Exists(candidate.Overlaps))
            {
                taken.Add(candidate);
            }
        }

        return [.. taken.Select(candidate =>
        {
            var (from, to) = (first.AddDays(candidate.Start), first.AddDays(candidate.End));
            return new Suggestion(from, to, candidate.Days, candidate.Cost, SetBookings(facts, from, to, DayPart.Whole).Bookings);
        })];
    }

    public PlanChange Book(PlanFacts facts, Suggestion suggestion) => SetBookings(facts, suggestion.From, suggestion.To, DayPart.Whole);

    /// <summary>
    /// One whole-day entry per run of consecutive dates whose bookings each count a whole day, one half-day entry per date
    /// whose booking counts a half day; a date counting anything else ends the run and makes no entry.
    /// </summary>
    public IReadOnlyList<CalendarEntry> CalendarEntries(int year, PlanFacts facts)
    {
        var entries = new List<CalendarEntry>();
        (DateOnly From, DateOnly To)? run = null;
        foreach (var (date, booking) in BookingsOf(year, facts).OrderBy(booking => booking.Key))
        {
            var counted = Counted(booking, Day(date, facts).Share);
            if (counted == WholeDay && run is { } open && open.To.AddDays(1) == date)
            {
                run = (open.From, date);
                continue;
            }

            if (run is { } ended)
            {
                entries.Add(new CalendarEntry(ended.From, ended.To, Half: false));
                run = null;
            }

            if (counted == WholeDay)
            {
                run = (date, date);
            }
            else if (counted == HalfDay)
            {
                entries.Add(new CalendarEntry(date, date, Half: true));
            }
        }

        if (run is { } last)
        {
            entries.Add(new CalendarEntry(last.From, last.To, Half: false));
        }

        return entries;
    }

    /// <summary>
    /// For bookings a drag erases when its anchor holds a booking that counts; for Brückentage when its anchor holds one.
    /// Otherwise it books or sets.
    /// </summary>
    public DragMode ModeOf(PlanFacts facts, DateOnly anchor, PlanLayer layer) => layer switch
    {
        PlanLayer.Bookings => Counted(facts.Plan.BookingOn(anchor), Day(anchor, facts).Share) > HalfDays.Zero ? DragMode.Erase : DragMode.Book,
        PlanLayer.EmployerDays => facts.Plan.EmployerDayOn(anchor) is null ? DragMode.Book : DragMode.Erase,
        _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, "Unknown plan layer."),
    };

    /// <summary>
    /// Covers the dates from the anchor to the end, both included. Bookings: erasing removes the bookings on the bookable
    /// dates, booking books each bookable date whole; a date that cannot be booked keeps what it holds. Brückentage: erasing
    /// removes those on the dates covered, setting sets every Monday–Friday date the Brückentag it takes — half where only
    /// half a working day is left beside its public holidays that count, else whole. Neither changes the other layer or a
    /// tick.
    /// </summary>
    public PlanChange Drag(PlanFacts facts, DateOnly anchor, DateOnly to, PlanLayer layer)
    {
        var erase = ModeOf(facts, anchor, layer) == DragMode.Erase;
        var (first, last) = anchor <= to ? (anchor, to) : (to, anchor);
        return layer == PlanLayer.Bookings
            ? SetBookings(facts, first, last, erase ? null : DayPart.Whole)
            : SetEmployerDays(facts, first, last, erase);
    }

    /// <summary>
    /// Bookings: cycles a bookable date's booking none → whole → half → none — none → half → none where its share is a
    /// half, a whole booking going to none; anywhere else nothing. Brückentage: cycles a Monday–Friday date's Brückentag
    /// none → whole → half → none — none → half → none where only half a working day is left beside its public holidays
    /// that count, a whole Brückentag going to none; on Saturday and Sunday nothing. A click never ticks: public holidays
    /// are ticked in «Mein Jahr» only.
    /// </summary>
    public PlanChange Click(PlanFacts facts, DateOnly date, PlanLayer layer) => layer switch
    {
        PlanLayer.Bookings => ClickBooking(facts, date),
        PlanLayer.EmployerDays => ClickEmployerDay(facts, date),
        _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, "Unknown plan layer."),
    };

    public PlanChange Tick(PlanFacts facts, HolidayTick tick, bool ticked) =>
        facts.HolidaysOn(tick.Date).Any(entry => entry.Offered && entry.Tick == tick)
            ? PlanChange.OfTick(tick, facts.Plan.IsTicked(tick), ticked)
            : PlanChange.None;

    /// <summary>
    /// Saving another canton than the one in force on the settings' start — a canton where there was none or none where
    /// there was one included — clears the ticks on the dates the new settings apply to: from their start until later saved
    /// settings take over.
    /// </summary>
    public PlanChange TicksClearedBy(PlanFacts facts, PlanSettings saved)
    {
        if (facts.Settings.InForceOn(saved.ValidFrom).Canton == saved.Canton)
        {
            return PlanChange.None;
        }

        var until = facts.Settings.NextStartAfter(saved.ValidFrom);
        return new PlanChange(
            [],
            [.. facts.Plan.Ticks
                .Where(tick => tick.Date >= saved.ValidFrom && (until is null || tick.Date < until))
                .OrderBy(tick => tick.Date)
                .ThenBy(tick => tick.Share)
                .Select(tick => new TickChange(tick.Date, tick.Share, Before: true, After: false))],
            []);
    }

    private static PlanChange ClickBooking(PlanFacts facts, DateOnly date)
    {
        var day = Day(date, facts);
        var booking = facts.Plan.BookingOn(date);
        DayPart? next = (day.Share, booking) switch
        {
            (WorkShare.Whole, null) => DayPart.Whole,
            (WorkShare.Whole, DayPart.Whole) => DayPart.Half,
            (WorkShare.Half, null) => DayPart.Half,
            (WorkShare.None, _) => booking,
            _ => null,
        };
        return PlanChange.OfBooking(date, booking, next);
    }

    private static PlanChange ClickEmployerDay(PlanFacts facts, DateOnly date)
    {
        if (!date.IsMondayToFriday())
        {
            return PlanChange.None;
        }

        var before = facts.Plan.EmployerDayOn(date);
        var set = EmployerDayTaking(date, facts);
        DayPart? next = (set, before) switch
        {
            (_, null) => set,
            (DayPart.Whole, DayPart.Whole) => DayPart.Half,
            _ => null,
        };
        return PlanChange.OfEmployerDay(date, before, next);
    }

    /// <summary>
    /// The Brückentag a gesture sets on a date: half where only half a working day is left beside the public holidays that
    /// count on it — a half one on a working weekday, or a weekday whose share is half — else whole.
    /// </summary>
    private static DayPart EmployerDayTaking(DateOnly date, PlanFacts facts) =>
        Day(date, facts).BesidePublicHolidays == WorkShare.Half ? DayPart.Half : DayPart.Whole;

    /// <summary>Sets the booking of every bookable date from the first to the last; a date that cannot be booked keeps its own.</summary>
    private static PlanChange SetBookings(PlanFacts facts, DateOnly first, DateOnly last, DayPart? after)
    {
        var changes = new List<BookingChange>();
        for (var date = first; date <= last; date = date.AddDays(1))
        {
            var before = facts.Plan.BookingOn(date);
            if (before != after && Day(date, facts).Share != WorkShare.None)
            {
                changes.Add(new BookingChange(date, before, after));
            }
        }

        return PlanChange.OfBookings(changes);
    }

    /// <summary>Removes every Brückentag from the first date to the last, or sets each Monday–Friday date's to the one it takes.</summary>
    private static PlanChange SetEmployerDays(PlanFacts facts, DateOnly first, DateOnly last, bool erase)
    {
        var changes = new List<EmployerDayChange>();
        for (var date = first; date <= last; date = date.AddDays(1))
        {
            var before = facts.Plan.EmployerDayOn(date);
            DayPart? after = erase ? null : EmployerDayTaking(date, facts);
            if (before != after && (erase || date.IsMondayToFriday()))
            {
                changes.Add(new EmployerDayChange(date, before, after));
            }
        }

        return PlanChange.OfEmployerDays(changes);
    }

    private static CarryOver? Typed(int year, PlanFacts facts) =>
        facts.TypedCarryOverInto(year) is { } typed ? new CarryOver(typed, Typed: true, Provisional: false) : null;

    private static CarryOver Proposal(int lastYear, CarryOver carriedIntoLastYear, PlanFacts facts)
    {
        var counted = HalfDays.Zero;
        var booked = false;
        foreach (var (date, booking) in BookingsOf(lastYear, facts))
        {
            counted += Counted(booking, Day(date, facts).Share);
            booked = true;
        }

        var left = YearlyDays(lastYear, facts) + carriedIntoLastYear.Amount - counted;
        var publicHolidaysMissing = booked
            && facts.Settings.InForceOn(PlanSettings.StartOf(lastYear)).Canton is { } canton
            && !facts.HasPublicHolidays(canton, lastYear);
        return new CarryOver(left > HalfDays.Zero ? left : HalfDays.Zero, Typed: false, publicHolidaysMissing || carriedIntoLastYear.Provisional);
    }

    private static HalfDays YearlyDays(int year, PlanFacts facts) => facts.Settings.InForceOn(PlanSettings.StartOf(year)).YearlyDaysOrPrefilled;

    private static IEnumerable<KeyValuePair<DateOnly, DayPart>> BookingsOf(int year, PlanFacts facts) =>
        facts.Plan.Bookings.Where(booking => booking.Key.Year == year);

    /// <summary>A booking counts what it books, never more than the date's work share.</summary>
    private static HalfDays Counted(DayPart? booking, WorkShare share) =>
        booking is { } part ? HalfDays.Min(part.Amount(), share.Amount()) : HalfDays.Zero;

    /// <summary>
    /// A bookable, unbooked date of whole work share whose two neighbours both have no work share, at least one of them
    /// because a day off — a public holiday that counts or a Brückentag — takes a working weekday's share.
    /// </summary>
    private static bool IsTip(DayShare day, DayPart? booking, PlanFacts facts)
    {
        if (day.Share != WorkShare.Whole || booking is not null)
        {
            return false;
        }

        var before = Day(day.Date.AddDays(-1), facts);
        var after = Day(day.Date.AddDays(1), facts);
        return before.Share == WorkShare.None
            && after.Share == WorkShare.None
            && (before.OffByDayOff || after.OffByDayOff);
    }

    /// <summary>
    /// A date's work share: its weekday's share in the settings in force — none on Saturday and Sunday — less what its days
    /// off take: the largest share of the public holidays that count on it plus its Brückentag's, never below none. An entry
    /// that does not count by itself counts once its own tick is set; a Brückentag lies on Monday to Friday only.
    /// </summary>
    private static DayShare Day(DateOnly date, PlanFacts facts)
    {
        var weekday = facts.Settings.InForceOn(date).ShareOn(date.DayOfWeek);
        var entries = facts.HolidaysOn(date);
        var employerDay = date.IsMondayToFriday() ? facts.Plan.EmployerDayOn(date) : null;
        if (entries.Count == 0 && employerDay is null)
        {
            return new DayShare(date, weekday, DayOff.None);
        }

        var off = new DayOff(
            [.. entries.Select(entry =>
            {
                var ticked = entry.Offered && facts.Plan.IsTicked(entry.Tick);
                return new PublicHolidayOnDay(entry, Counts: entry.CountsByItself || ticked, ticked);
            })],
            employerDay);
        return new DayShare(date, weekday, off);
    }

    private sealed record DayShare(DateOnly Date, WorkShare Weekday, DayOff Off)
    {
        public WorkShare Share { get; } = Weekday.Less(Off.Takes);

        /// <summary>The work share the public holidays that count leave, whatever the Brückentag takes.</summary>
        public WorkShare BesidePublicHolidays => Weekday.Less(Off.PublicHolidayTakes);

        public bool OffByDayOff => Weekday != WorkShare.None && Share == WorkShare.None;

        public DayKind Kind =>
            Off.PublicHolidayTakes != WorkShare.None ? DayKind.PublicHoliday
            : Off.EmployerDay is not null ? DayKind.EmployerDay
            : !Date.IsMondayToFriday() ? DayKind.Weekend
            : Weekday == WorkShare.None ? DayKind.FreeWeekday
            : DayKind.Workday;
    }

    /// <summary>The dates from today on that suggestions are made of, by index from the first: their work left and their off blocks.</summary>
    private sealed class Stretch
    {
        private readonly HalfDays[] costBefore;
        private readonly int[] anchorsBefore;
        private readonly List<(int Start, int End)> offBlocks = [];

        private Stretch(int count)
        {
            costBefore = new HalfDays[count + 1];
            anchorsBefore = new int[count + 1];
        }

        public static Stretch Of(DateOnly first, DateOnly last, PlanFacts facts)
        {
            var stretch = new Stretch(last.DayNumber - first.DayNumber + 1);
            var blockStart = -1;
            for (var index = 0; index < stretch.costBefore.Length - 1; index++)
            {
                var date = first.AddDays(index);
                var day = Day(date, facts);
                var workLeft = day.Share.Amount() - Counted(facts.Plan.BookingOn(date), day.Share);
                var anchor = day.Weekday != WorkShare.None && (day.Off.PublicHolidayTakes != WorkShare.None || day.Off.EmployerDay is not null);
                stretch.costBefore[index + 1] = stretch.costBefore[index] + workLeft;
                stretch.anchorsBefore[index + 1] = stretch.anchorsBefore[index] + (anchor ? 1 : 0);

                if (workLeft == HalfDays.Zero && blockStart < 0)
                {
                    blockStart = index;
                }
                else if (workLeft != HalfDays.Zero && blockStart >= 0)
                {
                    stretch.offBlocks.Add((blockStart, index - 1));
                    blockStart = -1;
                }
            }

            if (blockStart >= 0)
            {
                stretch.offBlocks.Add((blockStart, stretch.costBefore.Length - 2));
            }

            return stretch;
        }

        /// <summary>Every run from one off block to the same or a later one holding an anchor and costing half a day up to <paramref name="left"/>.</summary>
        public List<Candidate> Candidates(HalfDays left)
        {
            var candidates = new List<Candidate>();
            for (var from = 0; from < offBlocks.Count; from++)
            {
                var start = offBlocks[from].Start;
                for (var to = from; to < offBlocks.Count; to++)
                {
                    var end = offBlocks[to].End;
                    var cost = costBefore[end + 1] - costBefore[start];
                    if (cost > left)
                    {
                        break;
                    }

                    if (cost >= HalfDay && anchorsBefore[end + 1] > anchorsBefore[start])
                    {
                        candidates.Add(new Candidate(start, end, cost));
                    }
                }
            }

            return candidates;
        }
    }

    private readonly record struct Candidate(int Start, int End, HalfDays Cost)
    {
        public int Days => End - Start + 1;

        /// <summary>More days per cost first, then the earlier start, then the lower cost.</summary>
        public static int Rank(Candidate a, Candidate b)
        {
            var byDaysPerCost = ((long)b.Days * a.Cost.Value).CompareTo((long)a.Days * b.Cost.Value);
            return byDaysPerCost != 0 ? byDaysPerCost
                : a.Start != b.Start ? a.Start.CompareTo(b.Start)
                : a.Cost.CompareTo(b.Cost);
        }

        public bool Overlaps(Candidate other) => Start <= other.End && other.Start <= End;
    }
}
