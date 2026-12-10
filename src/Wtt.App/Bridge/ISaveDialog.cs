namespace Wtt.App.Bridge;

/// <summary>Windows' save dialog, shown to the person over the app's window, from any thread.</summary>
internal interface ISaveDialog
{
    /// <param name="fileName">The file name the dialog proposes.</param>
    /// <param name="fileType">What the files of the type are called, as the dialog's filter names them.</param>
    /// <param name="extension">The type's extension, without its dot.</param>
    /// <returns>The full path the person chose, or null when they cancelled.</returns>
    Task<string?> SaveAsAsync(string fileName, string fileType, string extension);
}
