namespace Markpad.Adapter.Documents.Services;

using System;
using System.Globalization;
using System.IO;
using System.IO.Abstractions;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Writes a pasted image, or copies a dropped file, into an attachment folder under the first free name (docs/SDD.md
/// section 5.4).
/// </summary>
internal sealed class AttachmentWriter : IAttachmentWriter
{
    #region Private Fields

    /// <summary>
    /// The highest number a taken name is given before the write gives up.
    /// </summary>
    private const int HighestNumber = 999;

    /// <summary>
    /// Reaches the file system.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Writes each candidate through a temporary file.
    /// </summary>
    private readonly AtomicFileWriter _writer;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="AttachmentWriter"/> class.
    /// </summary>
    /// <param name="fileSystem">Reaches the file system.</param>
    /// <param name="writer">Writes each candidate through a temporary file.</param>
    public AttachmentWriter(IFileSystem fileSystem, AtomicFileWriter writer)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(writer);
        this._fileSystem = fileSystem;
        this._writer = writer;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public async Task<DocumentPath?> WriteAsync(
        FolderPath folder,
        AttachmentName name,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        try
        {
            return await this.WriteFirstFreeAsync(
                folder,
                name,
                candidate => this._writer.TryWriteNewAsync(candidate, content, cancellationToken))
                .ConfigureAwait(false);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public async Task<DocumentPath?> CopyAsync(
        FolderPath folder,
        AttachmentName name,
        DocumentPath source,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await this.WriteFirstFreeAsync(
                folder,
                name,
                candidate => this._writer.TryCopyNewAsync(candidate, source.Value, cancellationToken))
                .ConfigureAwait(false);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Writes under the name, or under the name with the first number not taken.
    /// </summary>
    /// <param name="folder">The attachment folder.</param>
    /// <param name="name">The name.</param>
    /// <param name="tryWriteNew">Writes the file under a candidate path, or tells that the name is taken.</param>
    /// <returns>The file written, or <see langword="null"/> when every number was taken.</returns>
    private async Task<DocumentPath?> WriteFirstFreeAsync(
        FolderPath folder,
        AttachmentName name,
        Func<string, Task<bool>> tryWriteNew)
    {
        this._fileSystem.Directory.CreateDirectory(folder.Value);
        int number = 1;
        while (number <= HighestNumber
            && !await tryWriteNew(this.PathFor(folder, name, number)).ConfigureAwait(false))
        {
            number++;
        }

        return number <= HighestNumber ? new DocumentPath(this.PathFor(folder, name, number)) : null;
    }

    /// <summary>
    /// Builds a candidate path: the name itself first, then the name with a number before its extension.
    /// </summary>
    /// <param name="folder">The attachment folder.</param>
    /// <param name="name">The name.</param>
    /// <param name="number">The candidate's number, from 1.</param>
    /// <returns>The path.</returns>
    private string PathFor(FolderPath folder, AttachmentName name, int number)
    {
        IPath path = this._fileSystem.Path;
        string file = number == 1
            ? name.Value
            : string.Create(
                CultureInfo.InvariantCulture,
                $"{path.GetFileNameWithoutExtension(name.Value)} {number}{path.GetExtension(name.Value)}");
        return path.Combine(folder.Value, file);
    }

    #endregion
}
