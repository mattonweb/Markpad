namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// The encoding a new file is saved in: the <c>newFileEncoding</c> setting (PRD EDIT-17).
/// </summary>
public enum NewFileEncoding
{
    /// <summary>
    /// UTF-8 without a byte-order mark, written <c>utf8</c>: the default.
    /// </summary>
    Utf8,

    /// <summary>
    /// UTF-8 with a byte-order mark, written <c>utf8bom</c>.
    /// </summary>
    Utf8WithByteOrderMark,

    /// <summary>
    /// UTF-16, little-endian, with a byte-order mark, written <c>utf16le</c>.
    /// </summary>
    Utf16LittleEndian,

    /// <summary>
    /// UTF-16, big-endian, with a byte-order mark, written <c>utf16be</c>.
    /// </summary>
    Utf16BigEndian,
}
