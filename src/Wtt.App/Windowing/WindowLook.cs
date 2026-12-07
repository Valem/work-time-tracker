using Microsoft.Win32;

namespace Wtt.App.Windowing;

/// <summary>
/// The page's own background and text colours for Windows' light or dark app mode, or the system's in a contrast theme,
/// so the window shows what the page will paint from its first frame on, and the host's own message stays readable.
/// They repeat the page's <c>--page</c> and <c>--text</c> (src/ui/src/styles.css); a change there changes them here.
/// </summary>
internal sealed record WindowLook(Color Background, Color Text)
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private static readonly WindowLook Light = new(Color.FromArgb(0xf6, 0xf5, 0xf2), Color.FromArgb(0x1d, 0x21, 0x25));
    private static readonly WindowLook Dark = new(Color.FromArgb(0x18, 0x19, 0x1b), Color.FromArgb(0xe7, 0xe6, 0xe3));

    public static WindowLook ForThisSession()
    {
        if (SystemInformation.HighContrast)
        {
            return new WindowLook(SystemColors.Window, SystemColors.WindowText);
        }

        return AppsUseDarkMode() ? Dark : Light;
    }

    private static bool AppsUseDarkMode()
    {
        try
        {
            using var personalize = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return personalize?.GetValue("AppsUseLightTheme") is int and 0;
        }
        catch (Exception failure) when (failure is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }
}
