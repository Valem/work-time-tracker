using System.Globalization;
using System.Text;
using Wtt.Domain.Planning;

namespace Wtt.Application.Planning;

/// <summary>The host's texts for a year's calendar file: the calendar's name and the titles of a whole and a half day's entry.</summary>
public sealed record CalendarTexts(string CalendarName, string WholeDayTitle, string HalfDayTitle);

/// <summary>
/// Writes a year's calendar entries as iCalendar text that Outlook imports as a calendar of its own: one all-day, out-of-office
/// event per entry, no reminder. Lines end in CRLF and are folded at 75 octets of UTF-8; the host writes the text as UTF-8
/// without a byte-order mark.
/// </summary>
public static class HolidayCalendar
{
    private const string LineEnd = "\r\n";
    private const int MaxLineOctets = 75;
    private const string ProductId = "-//Valem//Work Time Tracker//DE";

    public static string Text(int year, IReadOnlyList<CalendarEntry> entries, CalendarTexts texts, DateTimeOffset stamp)
    {
        var calendar = new StringBuilder();
        void Line(string line) => calendar.Append(Folded(line));

        Line("BEGIN:VCALENDAR");
        Line("VERSION:2.0");
        Line("PRODID:" + ProductId);
        Line("X-WR-CALNAME:" + Escaped(texts.CalendarName));

        var dtStamp = stamp.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        foreach (var entry in entries)
        {
            Line("BEGIN:VEVENT");
            Line("UID:" + Uid(year, entry));
            Line("DTSTAMP:" + dtStamp);
            Line("SUMMARY:" + Escaped(entry.Half ? texts.HalfDayTitle : texts.WholeDayTitle));
            Line("DTSTART;VALUE=DATE:" + DateValue(entry.From));
            Line("DTEND;VALUE=DATE:" + DateValue(entry.To.AddDays(1)));
            Line("TRANSP:OPAQUE");
            Line("X-MICROSOFT-CDO-BUSYSTATUS:OOF");
            Line("X-MICROSOFT-CDO-ALLDAYEVENT:TRUE");
            Line("END:VEVENT");
        }

        Line("END:VCALENDAR");
        return calendar.ToString();
    }

    private static string Uid(int year, CalendarEntry entry) =>
        string.Create(CultureInfo.InvariantCulture, $"ferien-{year}-{DateValue(entry.From)}-{DateValue(entry.To)}@worktimetracker");

    private static string DateValue(DateOnly date) => date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

    private static string Escaped(string text)
    {
        var escaped = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            switch (c)
            {
                case '\\': escaped.Append(@"\\"); break;
                case ';': escaped.Append(@"\;"); break;
                case ',': escaped.Append(@"\,"); break;
                case '\r' when i + 1 < text.Length && text[i + 1] == '\n': break;
                case '\r' or '\n': escaped.Append(@"\n"); break;
                default:
                    if (!char.IsControl(c) || c == '\t')
                    {
                        escaped.Append(c);
                    }

                    break;
            }
        }

        return escaped.ToString();
    }

    /// <summary>
    /// The content line with a CRLF after each piece of at most 75 octets; every piece after the first starts with a space,
    /// which counts towards its 75. A character is never split across two pieces.
    /// </summary>
    private static string Folded(string line)
    {
        var folded = new StringBuilder(line.Length + LineEnd.Length);
        var octets = 0;
        foreach (var rune in line.EnumerateRunes())
        {
            if (octets + rune.Utf8SequenceLength > MaxLineOctets)
            {
                folded.Append(LineEnd).Append(' ');
                octets = 1;
            }

            folded.Append(rune.ToString());
            octets += rune.Utf8SequenceLength;
        }

        return folded.Append(LineEnd).ToString();
    }
}
