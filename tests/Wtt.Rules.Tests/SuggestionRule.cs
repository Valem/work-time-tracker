using Wtt.Domain.Planning;
using static Wtt.Rules.Tests.Support.Plans;

namespace Wtt.Rules.Tests;

public sealed class SuggestionRule
{
    [Fact]
    public void BR_024_suggestion()
    {
        var rule = new RuleScenarios();

        rule.Check("ZH 2027, 25 days, today 04.01, nothing booked: exactly 06.–09.05 (4 for 1), 20.–29.03 (10 for 4), 15.–23.05 (9 for 4), in that order", () =>
            Assert.Equal(
                ["2027-05-06..2027-05-09 4 for 1", "2027-03-20..2027-03-29 10 for 4", "2027-05-15..2027-05-23 9 for 4"],
                Listed(Zurich(25), "2027-01-04")));

        rule.Check("a Brückentag on Friday 07.05: 01.–09.05 (9 for 3), 20.–29.03, 15.–23.05; the stretch off already costs nothing and is not listed", () =>
            Assert.Equal(
                ["2027-05-01..2027-05-09 9 for 3", "2027-03-20..2027-03-29 10 for 4", "2027-05-15..2027-05-23 9 for 4"],
                Listed(Zurich(25).EmployerDays(DayPart.Whole, "2027-05-07"), "2027-01-04")));

        rule.Check("none costs more than the year's left: with yearly days 2 only 06.–09.05", () =>
            Assert.Equal(["2027-05-06..2027-05-09 4 for 1"], Listed(Zurich(2), "2027-01-04")));

        rule.Check("with today 10.12.2026, 01.–10.01 (10 for 5) follows the three as fourth", () =>
            Assert.Equal(
                ["2027-05-06..2027-05-09 4 for 1", "2027-03-20..2027-03-29 10 for 4", "2027-05-15..2027-05-23 9 for 4", "2027-01-01..2027-01-10 10 for 5"],
                Listed(Zurich(25), "2026-12-10")));

        rule.Check("only dates of the year from today on: none for 2026 with today 04.01.2027; a block that began before today starts today", () =>
        {
            Assert.Empty(Zurich(25).Suggestions(2026, "2027-01-04"));
            Assert.Equal(["2027-05-16..2027-05-23 8 for 4"], Listed(Zurich(25), "2027-05-16"));
        });

        rule.Check("a candidate holds a public holiday that counts or a Brückentag on a working weekday: weekend public holidays and a free Friday's make none", () =>
        {
            var weekends = new PlanScenario(Settings(2027, yearlyDays: 25, canton: Canton.ZH)).Loaded(Year(
                Canton.ZH,
                2027,
                Holiday("2027-05-01", "Tag der Arbeit"),
                Holiday("2027-08-01", "Bundesfeiertag", reach: HolidayReach.Country)));
            Assert.Empty(weekends.Suggestions(2027, "2027-01-04"));
            var freeFriday = new PlanScenario(Settings(2027, pensum: 80, free: "Fri", yearlyDays: 25, canton: Canton.ZH)).Loaded(Year(
                Canton.ZH,
                2027,
                Holiday("2027-01-01", "Neujahrstag", reach: HolidayReach.Country),
                Holiday("2027-06-25", "Synthetischer Feiertag")));
            Assert.Empty(freeFriday.Suggestions(2027, "2027-01-04"));
        });

        rule.Check("a date booked whole is off: booking 22.–25.03 takes 20.–29.03 off the list; a half booking leaves half the cost", () =>
        {
            var booked = Zurich(25).Booked(DayPart.Whole, MondaysToFridays("2027-03-22", 4));
            Assert.DoesNotContain(Listed(booked, "2027-01-04"), listed => listed.StartsWith("2027-03-20..2027-03-29", StringComparison.Ordinal));
            var half = Zurich(25).Booked(DayPart.Half, "2027-03-22", "2027-03-23", "2027-03-24", "2027-03-25");
            Assert.Contains("2027-03-20..2027-03-29 10 for 2", Listed(half, "2027-01-04"));
        });

        rule.Check("candidates that overlap one already taken are dropped; ties go to the earlier start: 26.03–04.04 (10 for 4) beside 20.–29.03", () =>
            Assert.DoesNotContain(Listed(Zurich(25), "2027-01-04"), listed => listed.StartsWith("2027-03-26", StringComparison.Ordinal)));

        rule.Check("booking one books its dates as a drag in book mode does: 20.–29.03 books 22.–25.03 whole, a half booking made whole; 4 days, left 21", () =>
        {
            var plan = Zurich(25).Booked(DayPart.Half, "2027-03-23");
            var suggestion = plan.Suggestions(2027, "2027-01-04").Single(listed => listed.From == D("2027-03-20"));
            Assert.Equal(
                ["2027-03-22 Whole", "2027-03-23 Whole", "2027-03-24 Whole", "2027-03-25 Whole"],
                suggestion.Bookings.Select(booking => $"{booking.Date:yyyy-MM-dd} {booking.After}"));
            var change = plan.Book(suggestion);
            Assert.Equal(["2027-03-22 Whole", "2027-03-23 Whole", "2027-03-24 Whole", "2027-03-25 Whole"], plan.BookingsBetween("2027-03-01", "2027-03-31"));
            Assert.Equal(Days(21), plan.Counts(2027, "2027-01-04").Left);
            plan.Undo(change);
            Assert.Equal(["2027-03-23 Half"], plan.BookingsBetween("2027-03-01", "2027-03-31"));
        });

        rule.AssertAllHold();
    }

    private static PlanScenario Zurich(decimal yearlyDays) =>
        new PlanScenario(Settings(2027, yearlyDays: yearlyDays, canton: Canton.ZH)).Loaded(Zurich2027);

    /// <summary>The suggestions in their order, each as "from..to days for cost".</summary>
    private static IReadOnlyList<string> Listed(PlanScenario plan, string today) =>
        [.. plan.Suggestions(2027, today).Select(suggestion => $"{suggestion.From:yyyy-MM-dd}..{suggestion.To:yyyy-MM-dd} {suggestion.DaysOff} for {suggestion.Cost}")];
}
