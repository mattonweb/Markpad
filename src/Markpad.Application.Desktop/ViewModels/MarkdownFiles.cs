namespace Markpad.Application.Desktop.ViewModels;

using System.IO;

/// <summary>
/// Tells a Markdown file by its extension: <c>.md</c>, <c>.markdown</c>, <c>.mdown</c> or <c>.mkd</c>, in any case.
/// Such a file opens as Markdown and any other as plain text (PRD PLAIN-1), until the status bar's switch shows its tab
/// the other way (PRD PLAIN-2).
/// </summary>
internal static class MarkdownFiles
{
    #region Public Methods

    /// <summary>
    /// Gets whether a path or file name has a Markdown extension.
    /// </summary>
    /// <param name="path">The path or file name.</param>
    /// <returns><see langword="true"/> when it has one.</returns>
    public static bool HasMarkdownExtension(string path)
    {
        string extension = Path.GetExtension(path).ToUpperInvariant();
        return extension is ".MD" or ".MARKDOWN" or ".MDOWN" or ".MKD";
    }

    #endregion Public Methods
}
