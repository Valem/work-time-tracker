using Wtt.Domain.Planning;
using static Wtt.Rules.Tests.Support.Plans;

namespace Wtt.Rules.Tests;

public sealed class TipRule
{
    [Fact]
    public void BR_020_tip()
    {
        var rule = new RuleScenarios();
        var zurich = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027);

        rule.Check("Friday 07.05 between Auffahrt and Saturday is a Tipp; its neighbours and the next Friday are not", () => Assert.Equal(
            [false, true, false, false],
            new[] { "2027-05-06", "2027-05-07", "2027-05-08", "2027-05-14" }.Select(date => zurich.Status(date).Tip)));

        rule.Check("beside a Brückentag: with one on Thursday 11.11, Friday 12.11 is a Tipp; without it, not", () =>
        {
            var brueckentag = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027);
            Assert.False(brueckentag.Status("2027-11-12").Tip);
            brueckentag.EmployerDays(DayPart.Whole, "2027-11-11");
            Assert.Equal([false, true], new[] { "2027-11-11", "2027-11-12" }.Select(date => brueckentag.Status(date).Tip));
        });

        rule.Check("with Friday free, Friday 12.11 beside the Brückentag is a free weekday and no Tipp", () =>
        {
            var freeFriday = new PlanScenario(Settings(2027, pensum: 80, free: "Fri", canton: Canton.ZH)).Loaded(Zurich2027).EmployerDays(DayPart.Whole, "2027-11-11");
            Assert.Equal((DayKind.FreeWeekday, false), (freeFriday.Status("2027-11-12").Kind, freeFriday.Status("2027-11-12").Tip));
        });

        rule.Check("a Brückentag on a free weekday takes no working weekday's share: with Thursday free, Friday 12.11 is no Tipp", () =>
        {
            var freeThursday = new PlanScenario(Settings(2027, pensum: 80, free: "Thu", canton: Canton.ZH)).Loaded(Zurich2027).EmployerDays(DayPart.Whole, "2027-11-11");
            Assert.False(freeThursday.Status("2027-11-12").Tip);
        });

        rule.Check("booked, it is no Tipp; a Brückentag on it leaves no work share, so it is none either", () =>
        {
            var booked = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027).Booked(DayPart.Half, "2027-05-07");
            Assert.False(booked.Status("2027-05-07").Tip);
            var brueckentag = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027).EmployerDays(DayPart.Whole, "2027-05-07");
            Assert.False(brueckentag.Status("2027-05-07").Tip);
        });

        rule.Check("a date of half work share is no Tipp: a half weekday, and a half Brückentag on the date", () =>
        {
            var halfFriday = new PlanScenario(Settings(2027, half: "Fri", canton: Canton.ZH)).Loaded(Zurich2027);
            Assert.False(halfFriday.Status("2027-05-07").Tip);
            var halfBrueckentag = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027).EmployerDays(DayPart.Half, "2027-05-07");
            Assert.False(halfBrueckentag.Status("2027-05-07").Tip);
        });

        rule.Check("a neighbour off for half a day only makes no Tipp: a half Brückentag on Thursday 11.11 leaves Friday 12.11 none", () =>
        {
            var halfThursday = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027).EmployerDays(DayPart.Half, "2027-11-11");
            Assert.False(halfThursday.Status("2027-11-12").Tip);
        });

        var fronleichnam = Year(
            Canton.ZH,
            2027,
            Holiday("2027-01-01", "Neujahrstag", reach: HolidayReach.Country),
            Holiday("2027-05-27", "Fronleichnam", HolidayKind.Optional));

        rule.Check("a neighbour's public holiday must count: unticked, the Friday after it is no Tipp; ticked, it is", () =>
        {
            var optional = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(fronleichnam);
            Assert.False(optional.Status("2027-05-28").Tip);
            optional.Tick("2027-05-27");
            Assert.True(optional.Status("2027-05-28").Tip);
        });

        rule.Check("two neighbours without work share, neither because of a day off, make no Tipp", () =>
        {
            var freeThursday = new PlanScenario(Settings(2027, free: "Thu", canton: Canton.ZH)).Loaded(Zurich2027);
            Assert.False(freeThursday.Status("2027-05-14").Tip);
            Assert.False(freeThursday.Status("2027-04-30").Tip);
        });

        rule.Check("a Monday before a Tuesday public holiday that counts, and before a Tuesday Brückentag, is a Tipp", () =>
        {
            var tuesday = new PlanScenario(Settings(2027, canton: Canton.ZH))
                .Loaded(Year(Canton.ZH, 2027, Holiday("2027-01-01", "Neujahrstag", reach: HolidayReach.Country), Holiday("2027-06-22", "Synthetischer Feiertag")))
                .EmployerDays(DayPart.Whole, "2027-08-17");
            Assert.Equal(
                [false, true, false, true],
                new[] { "2027-06-18", "2027-06-21", "2027-06-23", "2027-08-16" }.Select(date => tuesday.Status(date).Tip));
        });

        rule.AssertAllHold();
    }
}
