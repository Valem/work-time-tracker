using System.Globalization;
using Microsoft.Data.Sqlite;
using Wtt.Application.Ports;
using Wtt.Domain.Planning;

namespace Wtt.Infrastructure.Storage;

/// <summary>
/// The person's plan as entered: «Mein Jahr» saves in the order saved — superseded, never edited — one booking and one
/// Brückentag per date, the ticked public-holiday entries by date and share, one typed carry-over number per year, and the
/// layout. Nothing derived is stored.
/// </summary>
public sealed class SqlitePlanStore(SqliteDatabase database, TimeProvider clock) : IPlanStore
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string LayoutKey = "planner.layout";

    public Task<PlanInputs> ReadAsync(DateOnly from, DateOnly to)
    {
        using var connection = database.Connect();
        return Task.FromResult(new PlanInputs(
            ReadSettings(connection),
            ReadParts(connection, "plan_bookings", from, to),
            ReadTicks(connection, from, to),
            ReadParts(connection, "plan_employer_days", from, to),
            ReadCarryOverNumbers(connection)));
    }

    public Task<int?> FirstEntryYearAsync()
    {
        using var connection = database.Connect();
        using var query = Command(
            connection,
            null,
            """
            SELECT MIN(year) FROM (
                SELECT CAST(substr(MIN(date), 1, 4) AS INTEGER) AS year FROM plan_bookings
                UNION ALL
                SELECT MIN(year) FROM plan_carry_overs);
            """);
        return Task.FromResult(query.ExecuteScalar() is long year ? (int?)checked((int)year) : null);
    }

    public Task ApplyAsync(PlanChange change)
    {
        using var connection = database.Connect();
        using var transaction = connection.BeginTransaction(deferred: false);
        Apply(connection, transaction, change);
        transaction.Commit();
        return Task.CompletedTask;
    }

    public Task SaveSettingsAsync(PlanSettings settings, PlanChange ticksCleared, CarryOverInput carryOver)
    {
        if (carryOver.Year != settings.ValidFrom.Year)
        {
            throw new ArgumentException($"The carry-over is for {carryOver.Year}, the settings for {settings.ValidFrom.Year}.", nameof(carryOver));
        }

        var typed = carryOver.Typed is { } amount ? new CarryOverNumber(carryOver.Year, amount) : null;
        using var connection = database.Connect();
        using var transaction = connection.BeginTransaction(deferred: false);
        using var insert = Command(
            connection,
            transaction,
            """
            INSERT INTO plan_settings (valid_from, pensum, monday, tuesday, wednesday, thursday, friday, yearly_half_days, canton, saved_at)
            VALUES ($from, $pensum, $monday, $tuesday, $wednesday, $thursday, $friday, $yearly, $canton, $savedAt);
            """,
            ("$from", Text(settings.ValidFrom)),
            ("$pensum", settings.Pensum),
            ("$monday", (int)settings.MondayToFriday[0]),
            ("$tuesday", (int)settings.MondayToFriday[1]),
            ("$wednesday", (int)settings.MondayToFriday[2]),
            ("$thursday", (int)settings.MondayToFriday[3]),
            ("$friday", (int)settings.MondayToFriday[4]),
            ("$yearly", settings.YearlyDays is { } days ? days.Value : DBNull.Value),
            ("$canton", settings.Canton is { } canton ? canton.ToString() : DBNull.Value),
            ("$savedAt", clock.GetUtcNow().ToString("O", CultureInfo.InvariantCulture)));
        insert.ExecuteNonQuery();
        Apply(connection, transaction, ticksCleared);
        SaveCarryOver(connection, transaction, carryOver.Year, typed);
        transaction.Commit();
        return Task.CompletedTask;
    }

    public Task<YearLayout> LayoutAsync()
    {
        using var connection = database.Connect();
        using var query = Command(connection, null, "SELECT value FROM meta WHERE key = $key;", ("$key", LayoutKey));
        return Task.FromResult(Enum.TryParse<YearLayout>(query.ExecuteScalar() as string, out var layout) ? layout : YearLayout.Columns);
    }

    public Task SaveLayoutAsync(YearLayout layout)
    {
        using var connection = database.Connect();
        using var upsert = Command(
            connection,
            null,
            "INSERT OR REPLACE INTO meta (key, value) VALUES ($key, $value);",
            ("$key", LayoutKey),
            ("$value", layout.ToString()));
        upsert.ExecuteNonQuery();
        return Task.CompletedTask;
    }

    private static List<PlanSettings> ReadSettings(SqliteConnection connection)
    {
        using var query = Command(
            connection,
            null,
            "SELECT valid_from, pensum, monday, tuesday, wednesday, thursday, friday, yearly_half_days, canton FROM plan_settings ORDER BY id;");
        var settings = new List<PlanSettings>();
        using var reader = query.ExecuteReader();
        while (reader.Read())
        {
            settings.Add(new PlanSettings(
                Date(reader.GetString(0)),
                reader.GetInt32(1),
                [.. Enumerable.Range(2, 5).Select(column => Share(reader.GetInt32(column)))],
                reader.IsDBNull(7) ? null : new HalfDays(reader.GetInt32(7)),
                reader.IsDBNull(8) ? null : Cantons.Parse(reader.GetString(8)) ?? throw new InvalidDataException("Unknown canton in the plan settings.")));
        }

        return settings;
    }

    /// <summary>The whole or half day per date in a table of bookings or Brückentage.</summary>
    private static Dictionary<DateOnly, DayPart> ReadParts(SqliteConnection connection, string table, DateOnly from, DateOnly to)
    {
        using var query = Command(
            connection,
            null,
            $"SELECT date, part FROM {table} WHERE date >= $from AND date <= $to;",
            ("$from", Text(from)),
            ("$to", Text(to)));
        var parts = new Dictionary<DateOnly, DayPart>();
        using var reader = query.ExecuteReader();
        while (reader.Read())
        {
            parts[Date(reader.GetString(0))] = Enum.Parse<DayPart>(reader.GetString(1));
        }

        return parts;
    }

    private static List<CarryOverNumber> ReadCarryOverNumbers(SqliteConnection connection)
    {
        using var query = Command(connection, null, "SELECT year, half_days FROM plan_carry_overs ORDER BY year;");
        var numbers = new List<CarryOverNumber>();
        using var reader = query.ExecuteReader();
        while (reader.Read())
        {
            try
            {
                numbers.Add(new CarryOverNumber(reader.GetInt32(0), new HalfDays(reader.GetInt32(1))));
            }
            catch (ArgumentOutOfRangeException exception)
            {
                throw new InvalidDataException("A typed carry-over number lies outside what the planner takes.", exception);
            }
        }

        return numbers;
    }

    private static void SaveCarryOver(SqliteConnection connection, SqliteTransaction transaction, int year, CarryOverNumber? typed)
    {
        using var command = typed is { } number
            ? Command(
                connection,
                transaction,
                "INSERT OR REPLACE INTO plan_carry_overs (year, half_days) VALUES ($year, $halfDays);",
                ("$year", number.Year),
                ("$halfDays", number.Amount.Value))
            : Command(connection, transaction, "DELETE FROM plan_carry_overs WHERE year = $year;", ("$year", year));
        command.ExecuteNonQuery();
    }

    private static HashSet<HolidayTick> ReadTicks(SqliteConnection connection, DateOnly from, DateOnly to)
    {
        using var query = Command(
            connection,
            null,
            "SELECT date, share FROM plan_ticks WHERE date >= $from AND date <= $to;",
            ("$from", Text(from)),
            ("$to", Text(to)));
        var ticks = new HashSet<HolidayTick>();
        using var reader = query.ExecuteReader();
        while (reader.Read())
        {
            ticks.Add(new HolidayTick(Date(reader.GetString(0)), Enum.Parse<DayPart>(reader.GetString(1))));
        }

        return ticks;
    }

    private static void Apply(SqliteConnection connection, SqliteTransaction transaction, PlanChange change)
    {
        foreach (var booking in change.Bookings)
        {
            SetPart(connection, transaction, "plan_bookings", booking.Date, booking.After);
        }

        foreach (var employerDay in change.EmployerDays)
        {
            SetPart(connection, transaction, "plan_employer_days", employerDay.Date, employerDay.After);
        }

        foreach (var tick in change.Ticks)
        {
            using var command = Command(
                connection,
                transaction,
                tick.After
                    ? "INSERT OR IGNORE INTO plan_ticks (date, share) VALUES ($date, $share);"
                    : "DELETE FROM plan_ticks WHERE date = $date AND share = $share;",
                ("$date", Text(tick.Date)),
                ("$share", tick.Share.ToString()));
            command.ExecuteNonQuery();
        }
    }

    private static void SetPart(SqliteConnection connection, SqliteTransaction transaction, string table, DateOnly date, DayPart? after)
    {
        using var command = after is { } part
            ? Command(connection, transaction, $"INSERT OR REPLACE INTO {table} (date, part) VALUES ($date, $part);", ("$date", Text(date)), ("$part", part.ToString()))
            : Command(connection, transaction, $"DELETE FROM {table} WHERE date = $date;", ("$date", Text(date)));
        command.ExecuteNonQuery();
    }

    private static WorkShare Share(int halves) =>
        Enum.IsDefined((WorkShare)halves) ? (WorkShare)halves : throw new InvalidDataException("Unknown work share in the plan settings.");

    private static string Text(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static DateOnly Date(string text) => DateOnly.ParseExact(text, DateFormat, CultureInfo.InvariantCulture);

    private static SqliteCommand Command(SqliteConnection connection, SqliteTransaction? transaction, string sql, params (string Name, object Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return command;
    }
}
