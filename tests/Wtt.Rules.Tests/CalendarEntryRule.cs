using Wtt.Domain.Planning;
using static Wtt.Rules.Tests.Support.Plans;

namespace Wtt.Rules.Tests;

public sealed class CalendarEntryRule
{
    [Fact]
    public void BR_025_calendar_entry()
    {
        var rule = new RuleScenarios();

        rule.Check("ZH 2027: 30.03–02.04 and 05.04 whole, 19.04 under ticked Sechseläuten, 05.05 and 07.05 make five entries, the weekend ending the first run", () =>
        {
            var plan = Zurich()
                .Booked(DayPart.Whole, "2027-03-30", "2027-03-31", "2027-04-01", "2027-04-02", "2027-04-05", "2027-04-19", "2027-05-05", "2027-05-07");
            plan.Tick("2027-04-19");
            Assert.Equal(
                ["2027-03-30..2027-04-02 whole", "2027-04-05..2027-04-05 whole", "2027-04-19..2027-04-19 half", "2027-05-05..2027-05-05 whole", "2027-05-07..2027-05-07 whole"],
                Entries(plan));
        });

        rule.Check("a date counting anything else ends the run: a booking on Auffahrt counts nothing and makes no entry, a half booking its own", () =>
        {
            var plan = Zurich()
                .Booked(DayPart.Whole, "2027-05-04", "2027-05-05", "2027-05-06", "2027-05-07", "2027-05-11", "2027-05-13")
                .Booked(DayPart.Half, "2027-05-12");
            Assert.Equal(
                ["2027-05-04..2027-05-05 whole", "2027-05-07..2027-05-07 whole", "2027-05-11..2027-05-11 whole", "2027-05-12..2027-05-12 half", "2027-05-13..2027-05-13 whole"],
                Entries(plan));
        });

        rule.Check("Brückentage make no entry; a booking under a whole one counts nothing and makes none, a whole booking under a half one makes a half-day entry", () =>
        {
            var plan = Zurich()
                .EmployerDays(DayPart.Whole, "2027-12-22", "2027-12-27")
                .EmployerDays(DayPart.Half, "2027-12-24")
                .Booked(DayPart.Whole, "2027-12-21", "2027-12-22", "2027-12-23", "2027-12-24");
            Assert.Equal(["2027-12-21..2027-12-21 whole", "2027-12-23..2027-12-23 whole", "2027-12-24..2027-12-24 half"], Entries(plan));
        });

        rule.Check("public holidays and offered days not booked make no entry; only dates of the year count", () =>
        {
            var plan = Zurich().Booked(DayPart.Whole, "2026-12-31", "2027-12-29", "2027-12-30", "2027-12-31", "2028-01-03");
            plan.Tick("2027-09-13");
            Assert.Equal(["2027-12-29..2027-12-31 whole"], Entries(plan));
            Assert.Empty(Zurich().CalendarEntries(2027));
        });

        rule.AssertAllHold();
    }

    private static PlanScenario Zurich() => new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027);

    private static IReadOnlyList<string> Entries(PlanScenario plan) =>
        [.. plan.CalendarEntries(2027).Select(entry => $"{entry.From:yyyy-MM-dd}..{entry.To:yyyy-MM-dd} {(entry.Half ? "half" : "whole")}")];
}
