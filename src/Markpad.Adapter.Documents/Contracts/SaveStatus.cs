namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// How saving a file ended. On every outcome but <see cref="Saved"/>, the file on disk is as it was.
/// </summary>
public enum SaveStatus
{
    /// <summary>
    /// The file holds the text.
    /// </summary>
    Saved,

    /// <summary>
    /// The text holds a character the file's encoding cannot represent, so saving would lose it.
    /// </summary>
    Unencodable,

    /// <summary>
    /// Windows refused the write: the file or its folder is read-only, locked, or the user may not write there.
    /// </summary>
    Refused,
}
