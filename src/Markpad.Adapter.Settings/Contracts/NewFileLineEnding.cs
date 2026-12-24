namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// How the lines of a new file end: the <c>newFileLineEnding</c> setting (PRD EDIT-17).
/// </summary>
public enum NewFileLineEnding
{
    /// <summary>
    /// A carriage return then a line feed, as on Windows, written <c>crlf</c>: the default.
    /// </summary>
    CarriageReturnLineFeed,

    /// <summary>
    /// A line feed, as on Linux and macOS, written <c>lf</c>.
    /// </summary>
    LineFeed,
}
