namespace Markpad.Adapter.Documents.Services;

using System;
using System.Collections.Immutable;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Lists a folder's folders and files, off the caller's thread, since a folder on a network share can be slow.
/// </summary>
internal sealed class FolderReader : IFolderReader
{
    #region Private Fields

    /// <summary>
    /// What a listing skips and survives: system files are skipped, hidden ones kept, and an entry Windows will not
    /// describe is left out rather than failing the whole listing.
    /// </summary>
    private static readonly EnumerationOptions Options = new EnumerationOptions
    {
        AttributesToSkip = FileAttributes.System,
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
    };

    /// <summary>
    /// Reaches the file system.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FolderReader"/> class.
    /// </summary>
    /// <param name="fileSystem">Reaches the file system.</param>
    public FolderReader(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        this._fileSystem = fileSystem;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public async Task<FolderListing?> ListAsync(FolderPath folder, CancellationToken cancellationToken = default)
    {
        try
        {
            return await Task.Run(() => this.List(folder), cancellationToken).ConfigureAwait(false);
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
    /// Lists a folder.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns>What it holds.</returns>
    private FolderListing List(FolderPath folder)
    {
        IDirectory directory = this._fileSystem.Directory;
        return new FolderListing
        {
            Folders = directory.EnumerateDirectories(folder.Value, "*", Options)
                .Select(static path => new FolderPath(path))
                .ToImmutableArray(),
            Files = directory.EnumerateFiles(folder.Value, "*", Options)
                .Select(static path => new DocumentPath(path))
                .ToImmutableArray(),
        };
    }

    #endregion
}
