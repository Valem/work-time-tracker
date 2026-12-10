using System.Globalization;
using System.Resources;
using Wtt.Application.Planning;

namespace Wtt.Cli;

/// <summary>The App host's texts the CLI writes into a file, from the same resources the App reads.</summary>
internal static class HostTexts
{
    private static readonly ResourceManager Resources = new("Wtt.Cli.HostMessages", typeof(HostTexts).Assembly);

    public static CalendarTexts Calendar(int year) => new(
        string.Format(CultureInfo.InvariantCulture, Text("CalendarName"), year),
        Text("CalendarWholeDay"),
        Text("CalendarHalfDay"));

    private static string Text(string name) =>
        Resources.GetString(name, CultureInfo.InvariantCulture) ?? throw new MissingManifestResourceException(name);
}
