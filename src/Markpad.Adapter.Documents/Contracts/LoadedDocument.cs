namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// A text file read from disk: its session text, the format to write it back in, and the hash of its bytes.
/// </summary>
public sealed record LoadedDocument
{
    /// <summary>
    /// Gets the file's real location, after resolving every junction and symbolic link on the path the user opened
    /// (PRD OPEN-13). Markpad saves and watches this path.
    /// </summary>
    required public DocumentPath RealPath { get; init; }

    /// <summary>
    /// Gets the text, with every line break as <c>\n</c>.
    /// </summary>
    required public SessionText Text { get; init; }

    /// <summary>
    /// Gets the format to write the text back in.
    /// </summary>
    required public TextFormat Format { get; init; }

    /// <summary>
    /// Gets the hash of the bytes read.
    /// </summary>
    required public ContentHash Hash { get; init; }

    /// <summary>
    /// Gets a value indicating whether the file must open read-only, because it is not valid in the encoding it was
    /// decoded with and saving it would change bytes the user never edited (PRD OPEN-9).
    /// </summary>
    required public bool ReadOnly { get; init; }
}
