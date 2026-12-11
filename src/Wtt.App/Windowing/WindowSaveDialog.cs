using Wtt.App.Bridge;

namespace Wtt.App.Windowing;

/// <summary>
/// Windows' save dialog, modal to the app's window: asked from a bridge handler on the thread pool, shown on the window's
/// thread, answered once the person has chosen or cancelled. It proposes the file name, offers only the one type, adds the
/// extension when the person leaves it out and asks before it replaces a file.
/// </summary>
internal sealed class WindowSaveDialog : ISaveDialog
{
    private Form? owner;

    /// <summary>The window the dialog belongs to; set on the window's thread before the window is shown.</summary>
    public void BelongTo(Form window) => owner = window;

    /// <exception cref="InvalidOperationException">No window yet, or the window is closing.</exception>
    public Task<string?> SaveAsAsync(string fileName, string fileType, string extension)
    {
        var window = owner ?? throw new InvalidOperationException("The save dialog has no window to belong to.");
        var answer = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        window.BeginInvoke(() =>
        {
            try
            {
                answer.SetResult(Show(window, fileName, fileType, extension));
            }
            catch (Exception failure)
            {
                answer.SetException(failure);
            }
        });
        return answer.Task;
    }

    private static string? Show(Form window, string fileName, string fileType, string extension)
    {
        using var dialog = new SaveFileDialog
        {
            FileName = fileName,
            Filter = $"{fileType}|*.{extension}",
            DefaultExt = extension,
            AddExtension = true,
            OverwritePrompt = true,
            RestoreDirectory = true,
        };
        return dialog.ShowDialog(window) == DialogResult.OK ? dialog.FileName : null;
    }
}
