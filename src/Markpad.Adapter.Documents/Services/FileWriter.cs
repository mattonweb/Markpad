namespace Markpad.Adapter.Documents.Services;

using System;
using System.IO;
using System.IO.Abstractions;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Writes whole files through <see cref="AtomicFileWriter"/>, after resolving links on the path and creating the
/// parent folder.
/// </summary>
internal sealed class FileWriter : IFileWriter
{
    #region Private Fields

    /// <summary>
    /// The file system the parent folder is created in.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Resolves junctions and symbolic links.
    /// </summary>
    private readonly RealPathResolver _resolver;

    /// <summary>
    /// Writes the bytes.
    /// </summary>
    private readonly AtomicFileWriter _writer;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FileWriter"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system the parent folder is created in.</param>
    /// <param name="resolver">Resolves junctions and symbolic links.</param>
    /// <param name="writer">Writes the bytes.</param>
    public FileWriter(IFileSystem fileSystem, RealPathResolver resolver, AtomicFileWriter writer)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(writer);
        this._fileSystem = fileSystem;
        this._resolver = resolver;
        this._writer = writer;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public async Task<bool> WriteAsync(DocumentPath path, byte[] bytes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        try
        {
            DocumentPath real = this._resolver.Resolve(path);
            string folder = this._fileSystem.Path.GetDirectoryName(real.Value) ?? string.Empty;
            this._fileSystem.Directory.CreateDirectory(folder);
            await this._writer.WriteAsync(real.Value, bytes, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    #endregion
}
