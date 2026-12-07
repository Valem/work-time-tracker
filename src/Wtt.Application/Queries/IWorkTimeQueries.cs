using Wtt.Domain.Workdays;

namespace Wtt.Application.Queries;

public sealed record RecordingStatus(bool IsRecording, DateTimeOffset? LastRecorded);

/// <summary>
/// A week and today as one reading of the clock derives them: both read the facts up to <paramref name="Now"/>, so a use
/// still open ends there in each, and <paramref name="Today"/> is the week's own day when it lies inside.
/// </summary>
/// <param name="Now">The reading, at the laptop's current offset; its local date is today.</param>
public sealed record WeekAt(WorkWeek Week, Workday Today, DateTimeOffset Now);

public interface IWorkTimeQueries
{
    Task<WorkWeek> GetWeekAsync(DateOnly monday);

    /// <summary>The week from <paramref name="monday"/>, or without one the week holding today, and today, at one reading.</summary>
    Task<WeekAt> GetWeekAtAsync(DateOnly? monday);

    Task<Workday> GetDayAsync(DateOnly date);

    Task<RecordingStatus> GetRecordingStatusAsync();
}
