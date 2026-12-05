namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The characters that end one line of a file.
/// </summary>
public enum LineEnding
{
    /// <summary>
    /// A line feed, as on Linux and macOS.
    /// </summary>
    LineFeed,

    /// <summary>
    /// A carriage return then a line feed, as on Windows.
    /// </summary>
    CarriageReturnLineFeed,

    /// <summary>
    /// A carriage return alone, as on classic Mac OS.
    /// </summary>
    CarriageReturn,
}
