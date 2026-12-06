namespace Markpad.Adapter.Settings.Services;

using System;
using System.IO;
using System.IO.Abstractions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// Writes one of the adapter's files by writing <c>name.pending</c> beside it and moving that over it, so a crash
/// mid-write leaves the previous file. Adapters never reference each other, so this does not use the documents
/// adapter's atomic save (docs/SDD.md section 12.5).
/// </summary>
internal sealed class PendingFileWriter
{
    /// <summary>
    /// The text files' encoding: UTF-8 with no byte-order mark.
    /// </summary>
    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// The file system.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="PendingFileWriter"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    public PendingFileWriter(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        this._fileSystem = fileSystem;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Writes a file's text, creating its folder.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <param name="name">The file's name.</param>
    /// <param name="text">The text.</param>
    /// <param name="cancellationToken">A token that cancels the write before the file is replaced.</param>
    /// <returns><see langword="true"/> when the file is on disk; <see langword="false"/> when Windows refused the
    /// write and the previous file remains.</returns>
    public async Task<bool> WriteAsync(
        StateFolder folder,
        string name,
        string text,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(text);
        string target = this._fileSystem.Path.Combine(folder.Value, name);
        string pending = target + ".pending";
        try
        {
            this._fileSystem.Directory.CreateDirectory(folder.Value);
            await this._fileSystem.File.WriteAllTextAsync(pending, text, Utf8, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            this._fileSystem.File.Move(pending, target, overwrite: true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    #endregion
}
