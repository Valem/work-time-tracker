using Wtt.Application.Planning;
using Wtt.Application.Ports;
using Wtt.Domain.Planning;

namespace Wtt.Application.PublicHolidays;

/// <summary>
/// When a host needs a canton's public holidays: for the year the planner shows and the year before, the dates another
/// screen shows, the year «Mein Jahr» saved a canton for, and today at start. A need is passed on only while the
/// canton-year is not loaded, so a stored year never shows as loading; the loads decide whether a request goes — never
/// for a year outside last year to the year after next, while one runs, or within an hour of a failure in this run.
/// </summary>
public sealed class PublicHolidayNeeds(IPlanStore plans, IPublicHolidayLoads loads, IFactJournal journal, TimeProvider clock)
{
    /// <summary>
    /// Needs the public holidays of the year the planner shows and of the year before, whose left the carry-over proposes.
    /// </summary>
    /// <returns>The canton-years passed on to the loads.</returns>
    /// <exception cref="PlanRefusedException">
    /// The year lies outside the planner's switch (<see cref="PlanRefusal.YearOutOfRange"/>); nothing was needed.
    /// </exception>
    public async Task<IReadOnlyList<(Canton Canton, int Year)>> NeedYearAsync(int year)
    {
        await new PlannerReach(journal, clock).ReachingAsync(year);
        return await NeedAsync(PlanSettings.StartOf(year - 1), new DateOnly(year, 12, 31));
    }

    /// <summary>Needs each canton-year in force somewhere from <paramref name="from"/> to <paramref name="to"/>.</summary>
    /// <returns>The canton-years passed on to the loads.</returns>
    public async Task<IReadOnlyList<(Canton Canton, int Year)>> NeedAsync(DateOnly from, DateOnly to)
    {
        var settings = new SettingsBook((await plans.ReadAsync(from, from)).Settings);
        var needed = new List<(Canton, int)>();
        foreach (var (canton, year) in settings.CantonYears(from, to))
        {
            if ((await loads.StateOfAsync(canton, year)).Status == LoadStatus.NotLoaded)
            {
                loads.Need(canton, year);
                needed.Add((canton, year));
            }
        }

        return needed;
    }
}
