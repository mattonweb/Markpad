namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Everything needed to write a document back as the bytes it was read from: its encoding, whether it starts with a
/// byte-order mark, and the ending of every line (docs/SDD.md section 5.1, PRD SAVE-2).
/// </summary>
public sealed record TextFormat
{
    /// <summary>
    /// Gets the encoding.
    /// </summary>
    required public CodePage Encoding { get; init; }

    /// <summary>
    /// Gets a value indicating whether the file starts with a byte-order mark.
    /// </summary>
    required public bool ByteOrderMark { get; init; }

    /// <summary>
    /// Gets the ending of every line break.
    /// </summary>
    required public LineEndings LineEndings { get; init; }
}
