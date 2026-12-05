namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// How reading a file ended. Every refusal is an expected outcome the window explains, not an error.
/// </summary>
public enum ReadStatus
{
    /// <summary>
    /// The file was read.
    /// </summary>
    Loaded,

    /// <summary>
    /// There is no file at the path.
    /// </summary>
    NotFound,

    /// <summary>
    /// The file is larger than 10 MB and was not read (PRD OPEN-10).
    /// </summary>
    TooLarge,

    /// <summary>
    /// The file is not text (PRD OPEN-11).
    /// </summary>
    NotText,

    /// <summary>
    /// Windows refused to read the file: it is locked, or the user may not read it.
    /// </summary>
    Unreadable,
}
