namespace Markpad.Adapter.Documents.Contracts;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Writes a pasted image, or copies a dropped file, into an attachment folder (PRD IMG-9, docs/SDD.md section 5.4).
/// </summary>
public interface IAttachmentWriter
{
    /// <summary>
    /// Writes a new file atomically, creating the folder when it is missing. A name already taken gets a number, as
    /// <c>plan 2.png</c>, so no file is ever replaced.
    /// </summary>
    /// <param name="folder">The attachment folder.</param>
    /// <param name="name">The name to write under, or to number when it is taken.</param>
    /// <param name="content">The file's bytes.</param>
    /// <param name="cancellationToken">A token that cancels the write before the file takes its name.</param>
    /// <returns>The file written, or <see langword="null"/> when Windows refused or every number was taken.</returns>
    Task<DocumentPath?> WriteAsync(
        FolderPath folder,
        AttachmentName name,
        byte[] content,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies a file into a new file the same way, atomically and under a free name, creating the folder when it is
    /// missing. The file is read as it is copied, so its size does not matter.
    /// </summary>
    /// <param name="folder">The attachment folder.</param>
    /// <param name="name">The name to copy under, or to number when it is taken.</param>
    /// <param name="source">The file to copy.</param>
    /// <param name="cancellationToken">A token that cancels the copy before the file takes its name.</param>
    /// <returns>
    /// The file written, or <see langword="null"/> when the file could not be read, Windows refused the copy or every
    /// number was taken.
    /// </returns>
    Task<DocumentPath?> CopyAsync(
        FolderPath folder,
        AttachmentName name,
        DocumentPath source,
        CancellationToken cancellationToken = default);
}
