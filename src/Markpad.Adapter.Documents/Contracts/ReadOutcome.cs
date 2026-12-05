namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The result of reading a file: the document, or the reason it was not read.
/// </summary>
public sealed record ReadOutcome
{
    /// <summary>
    /// Gets how reading ended.
    /// </summary>
    required public ReadStatus Status { get; init; }

    /// <summary>
    /// Gets the document when <see cref="Status"/> is <see cref="ReadStatus.Loaded"/>; otherwise
    /// <see langword="null"/>.
    /// </summary>
    public LoadedDocument? Document { get; init; }

    /// <summary>
    /// Gets the file's size when it is known, which the message for a file too large to open names.
    /// </summary>
    public FileSize? Size { get; init; }
}
