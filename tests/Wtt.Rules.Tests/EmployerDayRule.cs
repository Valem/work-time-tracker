using Wtt.Domain.Planning;
using static Wtt.Rules.Tests.Support.Plans;

namespace Wtt.Rules.Tests;

public sealed class EmployerDayRule
{
    [Fact]
    public void BR_021_employer_day()
    {
        var rule = new RuleScenarios();

        rule.Check("a whole Brückentag on Friday 07.05 leaves it no work share: a click books nothing, yearly stays 20 and nothing counts", () =>
        {
            var plan = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027).EmployerDays(DayPart.Whole, "2027-05-07");
            var friday = plan.Status("2027-05-07");
            Assert.Equal((DayKind.EmployerDay, WorkShare.None, (DayPart?)DayPart.Whole), (friday.Kind, friday.Share, friday.Off.EmployerDay));
            Assert.True(plan.Click("2027-05-07").IsEmpty);
            Assert.Equal((Days(20), Days(0), Days(0), Days(20)), Figures(plan.Counts(2027, "2027-01-04")));
        });

        rule.Check("a half Brückentag on Friday 24.12 leaves half bookable: a click books ½, which counts 0.5", () =>
        {
            var plan = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027).EmployerDays(DayPart.Half, "2027-12-24");
            Assert.Equal(WorkShare.Half, plan.Status("2027-12-24").Share);
            plan.Click("2027-12-24");
            Assert.Equal(((DayPart?)DayPart.Half, Days(0.5m)), (plan.Status("2027-12-24").Booking, plan.Status("2027-12-24").Counted));
            Assert.Equal(Days(0.5m), plan.Counts(2027, "2027-01-04").Planned);
        });

        rule.Check("a half Brückentag on Monday 19.04 with Sechseläuten ticked leaves no share", () =>
        {
            var plan = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027).EmployerDays(DayPart.Half, "2027-04-19");
            plan.Tick("2027-04-19");
            Assert.Equal((WorkShare.None, false), (plan.Status("2027-04-19").Share, plan.Status("2027-04-19").Bookable));
        });

        rule.Check("on a free weekday it takes nothing: with 80 % and Friday free, one on Friday 07.05 changes no count", () =>
        {
            var without = new PlanScenario(Settings(2027, pensum: 80, free: "Fri", canton: Canton.ZH)).Loaded(Zurich2027)
                .Booked(DayPart.Whole, "2027-05-07", "2027-05-10");
            var with = new PlanScenario(Settings(2027, pensum: 80, free: "Fri", canton: Canton.ZH)).Loaded(Zurich2027)
                .Booked(DayPart.Whole, "2027-05-07", "2027-05-10")
                .EmployerDays(DayPart.Whole, "2027-05-07");
            Assert.Equal(without.Counts(2027, "2027-01-04"), with.Counts(2027, "2027-01-04"));
            Assert.Equal((WorkShare.None, Days(0)), (with.Status("2027-05-07").Share, with.Status("2027-05-07").Counted));
        });

        rule.Check("it counts no holiday day; a booking on it counts as BR-016 says: 0 under a whole one and kept, 0.5 under a half one", () =>
        {
            var plan = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027)
                .Booked(DayPart.Whole, "2027-05-07", "2027-12-24")
                .EmployerDays(DayPart.Whole, "2027-05-07")
                .EmployerDays(DayPart.Half, "2027-12-24");
            Assert.Equal(
                [((DayPart?)DayPart.Whole, Days(0)), (DayPart.Whole, Days(0.5m))],
                new[] { "2027-05-07", "2027-12-24" }.Select(plan.Status).Select(status => (status.Booking, status.Counted)));
            Assert.Equal((Days(20), Days(0), Days(0.5m), Days(19.5m)), Figures(plan.Counts(2027, "2027-01-04")));
        });

        rule.Check("it lies on Monday to Friday: one held on Saturday 08.05 is no day off", () =>
        {
            var saturday = new PlanScenario(Settings(2027)).EmployerDays(DayPart.Whole, "2027-05-08").Status("2027-05-08");
            Assert.Equal((DayKind.Weekend, (DayPart?)null), (saturday.Kind, saturday.Off.EmployerDay));
        });

        rule.Check("a public holiday that counts names the date before the Brückentag on it; the Brückentag stays among its reasons", () =>
        {
            var auffahrt = new PlanScenario(Settings(2027, canton: Canton.ZH)).Loaded(Zurich2027).EmployerDays(DayPart.Whole, "2027-05-06").Status("2027-05-06");
            Assert.Equal((DayKind.PublicHoliday, (DayPart?)DayPart.Whole, WorkShare.None), (auffahrt.Kind, auffahrt.Off.EmployerDay, auffahrt.Share));
        });

        rule.AssertAllHold();
    }

    private static (HalfDays Yearly, HalfDays Taken, HalfDays Planned, HalfDays Left) Figures(YearLedger counts) =>
        (counts.Yearly, counts.Taken, counts.Planned, counts.Left);
}
