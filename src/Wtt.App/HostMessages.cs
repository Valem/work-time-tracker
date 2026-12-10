using System.Globalization;
using System.Resources;
using Wtt.Application.Planning;

namespace Wtt.App;

/// <summary>
/// The few messages the host shows itself, instead of the page, from its resources in the host's UI culture: a new
/// language adds a resource file and changes no code.
/// </summary>
internal static class HostMessages
{
    private static readonly ResourceManager Resources = new("Wtt.App.HostMessages", typeof(HostMessages).Assembly);

    public static string WebViewMissing => Text(nameof(WebViewMissing));

    public static string PageCrashed => Text(nameof(PageCrashed));

    public static string PagesFailed(string errorLog) => Format(nameof(PagesFailed), errorLog);

    public static string DataFileUnavailable(string errorLog) => Format(nameof(DataFileUnavailable), errorLog);

    /// <summary>The calendar file's texts, read and formatted as wtt-cli calendar reads them, so both write the same file.</summary>
    public static CalendarTexts Calendar(int year) =>
        new(CalendarName(year), Text("CalendarWholeDay"), Text("CalendarHalfDay"));

    /// <summary>The file named as the calendar it holds: «Ferien 2027.ics».</summary>
    public static string CalendarFileName(int year, string extension) => $"{CalendarName(year)}.{extension}";

    public static string CalendarFileType => Text(nameof(CalendarFileType));

    private static string CalendarName(int year) =>
        string.Format(CultureInfo.InvariantCulture, Text(nameof(CalendarName)), year);

    private static string Format(string name, params object[] values) =>
        string.Format(CultureInfo.CurrentUICulture, Text(name), values);

    private static string Text(string name) =>
        Resources.GetString(name, CultureInfo.CurrentUICulture) ?? throw new MissingManifestResourceException(name);
}
