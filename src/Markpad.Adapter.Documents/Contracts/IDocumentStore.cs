namespace Markpad.Adapter.Documents.Contracts;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Reads and saves text files, keeping their encoding, byte-order mark and line endings (docs/SDD.md sections 5.1
/// and 5.2).
/// </summary>
public interface IDocumentStore
{
    /// <summary>
    /// Reads a text file. The path is resolved to its real location first; a file over 10 MB or one that is not text
    /// is refused before its contents are decoded.
    /// </summary>
    /// <param name="path">The file, as the user opened it.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The document, or the reason it was not read.</returns>
    Task<ReadOutcome> ReadAsync(DocumentPath path, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads a text file in an encoding the user chose, rather than the one its bytes suggest (PRD EDIT-16). A
    /// byte-order mark of that encoding is still skipped.
    /// </summary>
    /// <param name="path">The file, as the user opened it.</param>
    /// <param name="encoding">The encoding, or <see langword="null"/> to detect it.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The document, read-only when its bytes are not valid in the encoding, or the reason it was not
    /// read.</returns>
    Task<ReadOutcome> ReadAsync(DocumentPath path, CodePage? encoding, CancellationToken cancellationToken);

    /// <summary>
    /// Saves text to a file at its real location: writes a temporary file beside it, then replaces the file with it,
    /// so a failed save never leaves a truncated file (PRD SAVE-1). A junction or link on the path stays in place.
    /// </summary>
    /// <param name="path">The file, as the user opened it.</param>
    /// <param name="text">The text.</param>
    /// <param name="format">The encoding, byte-order mark and line endings to write.</param>
    /// <param name="cancellationToken">A token that cancels the save before the file is replaced.</param>
    /// <returns>How saving ended.</returns>
    Task<SaveOutcome> SaveAsync(
        DocumentPath path,
        SessionText text,
        TextFormat format,
        CancellationToken cancellationToken = default);
}
