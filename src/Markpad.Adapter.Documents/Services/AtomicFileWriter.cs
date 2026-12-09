namespace Markpad.Adapter.Documents.Services;

using System;
using System.IO;
using System.IO.Abstractions;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Writes a file so that a crash or a failed write leaves the previous version intact: the bytes go to a temporary
/// file in the same folder, are flushed to disk, and then replace the file in one step (docs/SDD.md sections 5.2 and
/// 5.6).
/// </summary>
internal sealed class AtomicFileWriter
{
    #region Private Fields

    /// <summary>
    /// The file system the files are written to.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="AtomicFileWriter"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system the files are written to.</param>
    public AtomicFileWriter(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        this._fileSystem = fileSystem;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Writes bytes to the temporary file, flushes them to disk, and replaces the file with it, keeping the file's
    /// attributes; or moves it into place when the file does not exist yet. The temporary file never outlives the
    /// write. Input and output errors reach the caller.
    /// </summary>
    /// <param name="path">The file's full path, with links already resolved.</param>
    /// <param name="bytes">The bytes to write.</param>
    /// <param name="cancellationToken">A token that cancels the write before the file is replaced.</param>
    /// <returns>A task that completes when the file is written.</returns>
    public async Task WriteAsync(string path, byte[] bytes, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(bytes);
        string temporary = TemporaryPathFor(path, this._fileSystem.Path);
        try
        {
            await this.FillTemporaryAsync(temporary, stream => stream.WriteAsync(bytes, cancellationToken).AsTask())
                .ConfigureAwait(false);
            this.MoveIntoPlace(temporary, path);
        }
        finally
        {
            this.DeleteLeftover(temporary);
        }
    }

    /// <summary>
    /// Writes a new file the same way, but never replaces one: when a file already has the name, before or during
    /// the write, nothing is written. Other input and output errors reach the caller.
    /// </summary>
    /// <param name="path">The file's full path.</param>
    /// <param name="bytes">The bytes to write.</param>
    /// <param name="cancellationToken">A token that cancels the write before the file takes its name.</param>
    /// <returns>
    /// <see langword="true"/> when the file was written; <see langword="false"/> when the name is taken.
    /// </returns>
    public Task<bool> TryWriteNewAsync(string path, byte[] bytes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        return this.TryFillNewAsync(path, stream => stream.WriteAsync(bytes, cancellationToken).AsTask());
    }

    /// <summary>
    /// Copies a file to a new file the same way, never replacing one: when a file already has the name, before or
    /// during the copy, nothing is written. Input and output errors, a missing source among them, reach the caller.
    /// </summary>
    /// <param name="path">The new file's full path.</param>
    /// <param name="source">The file to copy.</param>
    /// <param name="cancellationToken">A token that cancels the copy before the file takes its name.</param>
    /// <returns>
    /// <see langword="true"/> when the file was copied; <see langword="false"/> when the name is taken.
    /// </returns>
    public Task<bool> TryCopyNewAsync(string path, string source, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(source);
        return this.TryFillNewAsync(path, async stream =>
        {
            using (FileSystemStream from = this._fileSystem.FileStream.New(
                source,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read))
            {
                await from.CopyToAsync(stream, cancellationToken).ConfigureAwait(false);
            }
        });
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gets the temporary file a write fills before replacing the real file: <c>.&lt;name&gt;.markpad-save</c> in
    /// the same folder, so the replace never crosses volumes.
    /// </summary>
    /// <param name="real">The real file.</param>
    /// <param name="path">The path helpers of the file system.</param>
    /// <returns>The temporary file's path.</returns>
    private static string TemporaryPathFor(string real, IPath path)
    {
        string folder = path.GetDirectoryName(real) ?? string.Empty;
        return path.Combine(folder, "." + path.GetFileName(real) + ".markpad-save");
    }

    /// <summary>
    /// Fills a temporary file and moves it to a name no file has, unless a file has the name already.
    /// </summary>
    /// <param name="path">The new file's full path.</param>
    /// <param name="fill">Writes the file's bytes to the temporary file's stream.</param>
    /// <returns>
    /// <see langword="true"/> when the file was written; <see langword="false"/> when the name is taken.
    /// </returns>
    private async Task<bool> TryFillNewAsync(string path, Func<Stream, Task> fill)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        if (this._fileSystem.File.Exists(path) || this._fileSystem.Directory.Exists(path))
        {
            return false;
        }

        string temporary = TemporaryPathFor(path, this._fileSystem.Path);
        try
        {
            await this.FillTemporaryAsync(temporary, fill).ConfigureAwait(false);
            return this.TryMoveNew(temporary, path);
        }
        finally
        {
            this.DeleteLeftover(temporary);
        }
    }

    /// <summary>
    /// Fills and flushes the temporary file.
    /// </summary>
    /// <param name="temporary">The temporary file.</param>
    /// <param name="fill">Writes the file's bytes to its stream.</param>
    /// <returns>A task that completes when the bytes are on disk.</returns>
    private async Task FillTemporaryAsync(string temporary, Func<Stream, Task> fill)
    {
        using (FileSystemStream stream = this._fileSystem.FileStream.New(
            temporary,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None))
        {
            await fill(stream).ConfigureAwait(false);
            stream.Flush(flushToDisk: true);
        }
    }

    /// <summary>
    /// Replaces the real file with the temporary file, keeping the real file's attributes, or moves the temporary
    /// file into place when the real file does not exist.
    /// </summary>
    /// <param name="temporary">The temporary file.</param>
    /// <param name="real">The real file.</param>
    private void MoveIntoPlace(string temporary, string real)
    {
        if (this._fileSystem.File.Exists(real))
        {
            this._fileSystem.File.Replace(temporary, real, destinationBackupFileName: null);
            return;
        }

        this._fileSystem.File.Move(temporary, real);
    }

    /// <summary>
    /// Deletes the temporary file when a failed write left it behind.
    /// </summary>
    /// <param name="temporary">The temporary file.</param>
    private void DeleteLeftover(string temporary)
    {
        try
        {
            this._fileSystem.File.Delete(temporary);
        }
        catch (IOException)
        {
            // A temporary file that cannot be deleted is overwritten by the next write.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }

    /// <summary>
    /// Moves the temporary file to a name no file has, without replacing one that took the name meanwhile.
    /// </summary>
    /// <param name="temporary">The temporary file.</param>
    /// <param name="path">The new file's path.</param>
    /// <returns><see langword="true"/> when it moved; <see langword="false"/> when the name was taken.</returns>
    private bool TryMoveNew(string temporary, string path)
    {
        try
        {
            this._fileSystem.File.Move(temporary, path, overwrite: false);
            return true;
        }
        catch (IOException) when (this._fileSystem.File.Exists(path))
        {
            return false;
        }
    }

    #endregion
}
