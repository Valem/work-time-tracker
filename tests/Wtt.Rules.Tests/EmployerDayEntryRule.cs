using Wtt.Domain.Planning;
using static Wtt.Rules.Tests.Support.Plans;

namespace Wtt.Rules.Tests;

public sealed class EmployerDayEntryRule
{
    [Fact]
    public void BR_022_entering_employer_days()
    {
        var rule = new RuleScenarios();

        rule.Check("clicks on Friday 07.05 go none → whole → half → none; on Saturday 08.05 a click changes nothing", () =>
        {
            var plan = Zurich();
            Assert.Equal([DayPart.Whole, DayPart.Half, null], Clicks(plan, "2027-05-07", 3));
            Assert.True(plan.Click("2027-05-08", PlanLayer.EmployerDays).IsEmpty);
            Assert.Empty(plan.EmployerDaysBetween("2027-05-08", "2027-05-09"));
        });

        rule.Check("a click cycles any Monday–Friday date: Auffahrt, a free Friday, a booked day", () =>
        {
            var plan = new PlanScenario(Settings(2027, pensum: 80, free: "Fri", canton: Canton.ZH)).Loaded(Zurich2027).Booked(DayPart.Whole, "2027-05-10");
            Assert.Equal(
                [DayPart.Whole, DayPart.Whole, DayPart.Whole],
                new[] { "2027-05-06", "2027-05-07", "2027-05-10" }.Select(date => Clicks(plan, date, 1).Single()));
        });

        rule.Check("Monday 13.09 with Knabenschiessen ticked leaves half a working day: clicks go none → half → none, a whole one goes to none", () =>
        {
            var plan = Zurich();
            plan.Tick("2027-09-13");
            Assert.Equal([new EmployerDayChange(D("2027-09-13"), null, DayPart.Half)], plan.Click("2027-09-13", PlanLayer.EmployerDays).EmployerDays);
            Assert.Equal([null], Clicks(plan, "2027-09-13", 1));
            Assert.Equal([null], Clicks(plan.EmployerDays(DayPart.Whole, "2027-09-13"), "2027-09-13", 1));
        });

        rule.Check("unticked, Knabenschiessen leaves a whole working day: clicks go none → whole; on a half Monday ticked it leaves none: none → whole", () =>
        {
            Assert.Equal([DayPart.Whole, DayPart.Half, null], Clicks(Zurich(), "2027-09-13", 3));
            var halfMonday = new PlanScenario(Settings(2027, half: "Mon", canton: Canton.ZH)).Loaded(Zurich2027);
            halfMonday.Tick("2027-09-13");
            Assert.Equal([DayPart.Whole, DayPart.Half, null], Clicks(halfMonday, "2027-09-13", 3));
        });

        rule.Check("a drag 13.–14.09 with Knabenschiessen ticked sets 13.09 half and 14.09 whole", () =>
        {
            var plan = Zurich();
            plan.Tick("2027-09-13");
            plan.Drag("2027-09-13", "2027-09-14", PlanLayer.EmployerDays);
            Assert.Equal(["2027-09-13 Half", "2027-09-14 Whole"], plan.EmployerDaysBetween("2027-09-01", "2027-09-30"));
        });

        rule.Check("a Monday whose share in the settings is half behaves the same: clicks go none → half → none, a drag sets it half", () =>
        {
            var halfMonday = new PlanScenario(Settings(2027, half: "Mon", canton: Canton.ZH)).Loaded(Zurich2027);
            Assert.Equal([DayPart.Half, null], Clicks(halfMonday, "2027-09-20", 2));
            halfMonday.Drag("2027-09-19", "2027-09-21", PlanLayer.EmployerDays);
            Assert.Equal(["2027-09-20 Half", "2027-09-21 Whole"], halfMonday.EmployerDaysBetween("2027-09-01", "2027-09-30"));
        });

        rule.Check("a drag Wednesday 22.12 → Sunday 26.12 sets 22.–24.12 whole; then 23.12 → 24.12 removes 23.–24.12", () =>
        {
            var plan = Zurich();
            plan.Drag("2027-12-22", "2027-12-26", PlanLayer.EmployerDays);
            Assert.Equal(["2027-12-22 Whole", "2027-12-23 Whole", "2027-12-24 Whole"], plan.EmployerDaysBetween("2027-12-01", "2027-12-31"));
            plan.Drag("2027-12-23", "2027-12-24", PlanLayer.EmployerDays);
            Assert.Equal(["2027-12-22 Whole"], plan.EmployerDaysBetween("2027-12-01", "2027-12-31"));
        });

        rule.Check("from an anchor without a Brückentag a drag makes a half one whole; the anchor may lie after the end", () =>
        {
            var plan = Zurich().EmployerDays(DayPart.Half, "2027-11-10");
            plan.Drag("2027-11-12", "2027-11-09", PlanLayer.EmployerDays);
            Assert.Equal(
                ["2027-11-09 Whole", "2027-11-10 Whole", "2027-11-11 Whole", "2027-11-12 Whole"],
                plan.EmployerDaysBetween("2027-11-01", "2027-11-30"));
        });

        rule.Check("an anchor holding a half Brückentag makes the drag remove those covered", () =>
        {
            var plan = Zurich().EmployerDays(DayPart.Half, "2027-11-09").EmployerDays(DayPart.Whole, "2027-11-10", "2027-11-12");
            plan.Drag("2027-11-09", "2027-11-11", PlanLayer.EmployerDays);
            Assert.Equal(["2027-11-12 Whole"], plan.EmployerDaysBetween("2027-11-01", "2027-11-30"));
        });

        rule.Check("it never changes a booking or a tick: bookings and ticks before and after are equal", () =>
        {
            var plan = Zurich().Booked(DayPart.Whole, "2027-04-19", "2027-12-22").Booked(DayPart.Half, "2027-05-07");
            plan.Tick("2027-04-19");
            var (bookings, ticks) = (plan.BookingsBetween("2027-01-01", "2027-12-31"), plan.TicksHeld());
            var changes = new[]
            {
                plan.Click("2027-05-07", PlanLayer.EmployerDays),
                plan.Click("2027-04-19", PlanLayer.EmployerDays),
                plan.Drag("2027-12-22", "2027-12-26", PlanLayer.EmployerDays),
                plan.Drag("2027-12-22", "2027-12-24", PlanLayer.EmployerDays),
            };
            Assert.All(changes, change => Assert.Equal((0, 0), (change.Bookings.Count, change.Ticks.Count)));
            Assert.Equal(bookings, plan.BookingsBetween("2027-01-01", "2027-12-31"));
            Assert.Equal(ticks, plan.TicksHeld());
        });

        rule.Check("undo restores each change", () =>
        {
            var plan = Zurich().EmployerDays(DayPart.Half, "2027-12-23");
            var click = plan.Click("2027-05-07", PlanLayer.EmployerDays);
            var drag = plan.Drag("2027-12-22", "2027-12-26", PlanLayer.EmployerDays);
            Assert.Equal(["2027-05-07 Whole", "2027-12-22 Whole", "2027-12-23 Whole", "2027-12-24 Whole"], plan.EmployerDaysBetween("2027-01-01", "2027-12-31"));
            plan.Undo(drag);
            Assert.Equal(["2027-05-07 Whole", "2027-12-23 Half"], plan.EmployerDaysBetween("2027-01-01", "2027-12-31"));
            plan.Undo(click);
            Assert.Equal(["2027-12-23 Half"], plan.EmployerDaysBetween("2027-01-01", "2027-12-31"));
        });

        rule.AssertAllHold();
    }

    private static PlanScenario Zurich() => new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027);

    /// <summary>The Brückentag the date holds after each of a number of clicks in the Brückentage layer.</summary>
    private static IReadOnlyList<DayPart?> Clicks(PlanScenario plan, string date, int clicks) =>
        [.. Enumerable.Range(0, clicks).Select(_ =>
        {
            plan.Click(date, PlanLayer.EmployerDays);
            return plan.Status(date).Off.EmployerDay;
        })];
}
