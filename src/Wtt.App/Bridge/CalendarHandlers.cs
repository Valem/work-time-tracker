using System.Security;
using System.Text;
using Wtt.App.Data;
using static Wtt.App.Bridge.BridgeValues;

namespace Wtt.App.Bridge;

/// <summary>
/// «Kalenderdatei»: the planner gives the year's calendar entries and their text, the person chooses where the file goes,
/// and the host writes it. The page names only the year: it can neither choose a path nor put a byte into the file, and
/// learns the file's name, never its folder. A year without an entry opens no dialog. Nothing here opens a connection.
/// </summary>
internal sealed class CalendarHandlers(Task<AppServices> services, ISaveDialog dialog)
{
    private const string Extension = "ics";

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <exception cref="BridgeRefusalException">fileNotWritten: the file could not be written; nothing half-written stays.</exception>
    public async Task<CalendarView> SaveAsync(CalendarRequest request)
    {
        var year = Year(request.Year);
        var app = await services;
        var file = await app.Planner.CalendarAsync(year, HostMessages.Calendar(year));
        if (file.Entries.Count == 0)
        {
            return new CalendarView(CalendarOutcome.Empty, 0, null);
        }

        var path = await dialog.SaveAsAsync(HostMessages.CalendarFileName(year, Extension), HostMessages.CalendarFileType, Extension);
        if (path is null)
        {
            return new CalendarView(CalendarOutcome.Cancelled, file.Entries.Count, null);
        }

        await WriteAsync(path, file.Text);
        return new CalendarView(CalendarOutcome.Saved, file.Entries.Count, Path.GetFileName(path));
    }

    /// <summary>
    /// Writes the text as UTF-8 without a byte-order mark, as wtt-cli calendar does, into a draft beside the file, then
    /// moves the draft over it: the file is either the whole new text or as it was.
    /// </summary>
    private static async Task WriteAsync(string path, string text)
    {
        var draft = $"{path}.{Path.GetRandomFileName()}.tmp";
        try
        {
            await File.WriteAllBytesAsync(draft, Utf8WithoutBom.GetBytes(text));
            File.Move(draft, path, overwrite: true);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or NotSupportedException or SecurityException)
        {
            Discard(draft);
            throw new BridgeRefusalException(RefusalCode.FileNotWritten, failure);
        }
    }

    private static void Discard(string draft)
    {
        try
        {
            File.Delete(draft);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or NotSupportedException or SecurityException)
        {
            // The refusal already reports the write's failure, which is what the error log needs.
        }
    }
}
