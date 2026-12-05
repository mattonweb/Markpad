namespace Markpad.Adapter.Documents.Entities;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// A file's bytes decoded to text, with its line breaks still as they were on disk.
/// </summary>
internal sealed record DecodedText
{
    /// <summary>
    /// Gets the decoded text, line breaks included as they were.
    /// </summary>
    required public string Raw { get; init; }

    /// <summary>
    /// Gets the encoding the bytes were decoded with.
    /// </summary>
    required public CodePage Encoding { get; init; }

    /// <summary>
    /// Gets a value indicating whether the bytes started with a byte-order mark.
    /// </summary>
    required public bool ByteOrderMark { get; init; }

    /// <summary>
    /// Gets a value indicating whether decoding lost information, so encoding the text again would not give the
    /// same bytes (PRD OPEN-9).
    /// </summary>
    required public bool Lossy { get; init; }
}
