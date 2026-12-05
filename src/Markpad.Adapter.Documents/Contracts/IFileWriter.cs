namespace Markpad.Adapter.Documents.Contracts;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Writes whole files that are not documents, such as an export and the images and assets beside it (PRD EXP-1).
/// </summary>
public interface IFileWriter
{
    /// <summary>
    /// Writes a file atomically, as a save does: a failed write leaves any earlier file at the path intact. Links on
    /// the path are resolved first, and a missing parent folder is created.
    /// </summary>
    /// <param name="path">The file to write.</param>
    /// <param name="bytes">The file's bytes.</param>
    /// <param name="cancellationToken">A token that cancels the write before the file is replaced.</param>
    /// <returns><see langword="true"/> when the file was written; <see langword="false"/> when it was refused.</returns>
    Task<bool> WriteAsync(DocumentPath path, byte[] bytes, CancellationToken cancellationToken = default);
}
