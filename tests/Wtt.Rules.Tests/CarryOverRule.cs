using Wtt.Domain.Planning;
using static Wtt.Rules.Tests.Support.Plans;

namespace Wtt.Rules.Tests;

public sealed class CarryOverRule
{
    [Fact]
    public void BR_023_carry_over()
    {
        var rule = new RuleScenarios();

        rule.Check("no canton, 100 %, 17 days booked in 2026: 3 are proposed for 2027, which leaves 23 with nothing booked", () =>
        {
            var plan = Booked2026(17);
            Assert.Equal(Proposed(3), plan.CarryInto(2027));
            Assert.Equal((Days(20), Days(23)), (plan.Counts(2027, "2027-01-04").Yearly, plan.Counts(2027, "2027-01-04").Left));
        });

        rule.Check("never below 0: 22 days booked in 2026 leave 2026 −2 and propose 0", () =>
        {
            var plan = Booked2026(22);
            Assert.Equal((Days(-2), Proposed(0)), (plan.Counts(2026, "2027-01-04").Left, plan.CarryInto(2027)));
        });

        rule.Check("the number typed for the year replaces the proposal, a negative one too", () =>
        {
            Assert.Equal(new CarryOver(Days(5), Typed: true, Provisional: false), Booked2026(17).Typed(2027, 5).CarryInto(2027));
            Assert.Equal(new CarryOver(Days(-3), Typed: true, Provisional: false), Booked2026(17).Typed(2027, -3).CarryInto(2027));
        });

        rule.Check("last year's left includes its own carry-over: 15 days booked in 2025 carry 5 into 2026, so 17 in 2026 carry 8 into 2027", () =>
        {
            var plan = Booked2026(17).Saved(Settings(2025)).Booked(DayPart.Whole, MondaysToFridays("2025-03-03", 15));
            Assert.Equal((Proposed(5), Proposed(8)), (plan.CarryInto(2026), plan.CarryInto(2027)));
            plan.Typed(2026, 1);
            Assert.Equal(Proposed(4), plan.CarryInto(2027));
        });

        rule.Check("0 where no earlier year holds a booking or a typed number: a file whose first booking lies in 2027", () =>
        {
            var plan = new PlanScenario(Settings(2026)).Booked(DayPart.Whole, "2027-03-01", "2028-03-01");
            Assert.Equal((Proposed(0), Proposed(0)), (plan.CarryInto(2026), plan.CarryInto(2027)));
            Assert.Equal(Proposed(19), plan.CarryInto(2028));
        });

        rule.Check("a typed number in an earlier year starts the proposals: 2 typed for 2025 and nothing booked carry 22 into 2026", () =>
        {
            var plan = new PlanScenario(Settings(2025)).Typed(2025, 2);
            Assert.Equal((Proposed(0), Proposed(22)), (plan.CarryInto(2024), plan.CarryInto(2026)));
        });

        rule.Check("provisional while last year holds a booking and its canton of 1 January had its public holidays not stored", () =>
        {
            var missing = new PlanScenario(Settings(2026, canton: Canton.ZH)).Booked(DayPart.Whole, MondaysToFridays("2026-03-02", 17));
            Assert.Equal(new CarryOver(Days(3), Typed: false, Provisional: true), missing.CarryInto(2027));
            missing.Loaded(Year(Canton.ZH, 2026, Holiday("2026-01-01", "Neujahrstag", reach: HolidayReach.Country)));
            Assert.Equal(Proposed(3), missing.CarryInto(2027));
        });

        rule.Check("not provisional where last year holds no booking, only a typed number", () =>
        {
            var typedOnly = new PlanScenario(Settings(2026, canton: Canton.ZH)).Typed(2026, 1);
            Assert.Equal(Proposed(21), typedOnly.CarryInto(2027));
        });

        rule.Check("provisional while last year's own carry-over is a provisional proposal; a number typed for last year ends it", () =>
        {
            var chain = new PlanScenario(Settings(2025, canton: Canton.ZH))
                .Loaded(Year(Canton.ZH, 2026, Holiday("2026-01-01", "Neujahrstag", reach: HolidayReach.Country)))
                .Booked(DayPart.Whole, MondaysToFridays("2025-03-03", 15))
                .Booked(DayPart.Whole, MondaysToFridays("2026-03-02", 17));
            Assert.Equal((true, true), (chain.CarryInto(2026).Provisional, chain.CarryInto(2027).Provisional));
            chain.Typed(2026, 5);
            Assert.Equal(Proposed(8), chain.CarryInto(2027));
        });

        rule.AssertAllHold();
    }

    /// <summary>100 %, no canton, the days booked whole on Monday to Friday from March 2026 on.</summary>
    private static PlanScenario Booked2026(int days) =>
        new PlanScenario(Settings(2026)).Booked(DayPart.Whole, MondaysToFridays("2026-03-02", days));

    private static CarryOver Proposed(decimal days) => new(Days(days), Typed: false, Provisional: false);
}
