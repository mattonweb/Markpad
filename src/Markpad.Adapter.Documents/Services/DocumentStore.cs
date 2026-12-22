namespace Markpad.Adapter.Documents.Services;

using System;
using System.IO;
using System.IO.Abstractions;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Entities;
using Microsoft.Extensions.Logging;

/// <summary>
/// Reads and saves text files at their real locations (docs/SDD.md sections 5.1 and 5.2).
/// </summary>
internal sealed class DocumentStore : IDocumentStore
{
    #region Private Fields

    /// <summary>
    /// The file system the documents are on.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Resolves junctions and symbolic links.
    /// </summary>
    private readonly RealPathResolver _resolver;

    /// <summary>
    /// Decodes bytes to text.
    /// </summary>
    private readonly TextDecoder _decoder;

    /// <summary>
    /// Writes files atomically.
    /// </summary>
    private readonly AtomicFileWriter _writer;

    /// <summary>
    /// The log, which records why a file could not be read or saved; the user sees only that it was not.
    /// </summary>
    private readonly ILogger<DocumentStore> _logger;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentStore"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system the documents are on.</param>
    /// <param name="resolver">Resolves junctions and symbolic links.</param>
    /// <param name="decoder">Decodes bytes to text.</param>
    /// <param name="writer">Writes files atomically.</param>
    /// <param name="logger">The log.</param>
    public DocumentStore(
        IFileSystem fileSystem,
        RealPathResolver resolver,
        TextDecoder decoder,
        AtomicFileWriter writer,
        ILogger<DocumentStore> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(decoder);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(logger);
        this._fileSystem = fileSystem;
        this._resolver = resolver;
        this._decoder = decoder;
        this._writer = writer;
        this._logger = logger;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public Task<ReadOutcome> ReadAsync(DocumentPath path, CancellationToken cancellationToken = default)
    {
        return this.ReadAsync(path, null, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<ReadOutcome> ReadAsync(
        DocumentPath path,
        CodePage? encoding,
        CancellationToken cancellationToken)
    {
        try
        {
            DocumentPath real = this._resolver.Resolve(path);
            return await this.ReadResolvedAsync(real, encoding, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            this._logger.LogWarning(exception, "Could not read {Path}.", path.Value);
            return new ReadOutcome { Status = ReadStatus.Unreadable };
        }
    }

    /// <inheritdoc/>
    public async Task<SaveOutcome> SaveAsync(
        DocumentPath path,
        SessionText text,
        TextFormat format,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(format);
        byte[]? bytes = TextEncoder.Encode(text, format);
        if (bytes is null)
        {
            return new SaveOutcome { Status = SaveStatus.Unencodable };
        }

        try
        {
            DocumentPath real = this._resolver.Resolve(path);
            await this._writer.WriteAsync(real.Value, bytes, cancellationToken).ConfigureAwait(false);
            return new SaveOutcome { Status = SaveStatus.Saved, Hash = ContentHasher.Hash(bytes), RealPath = real };
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            this._logger.LogWarning(exception, "Could not save {Path}.", path.Value);
            return new SaveOutcome { Status = SaveStatus.Refused };
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Names why bytes that did not decode were refused.
    /// </summary>
    /// <param name="bytes">The bytes read.</param>
    /// <returns>Too large when the file grew past the limit while it was read; otherwise not text.</returns>
    private static ReadStatus Refusal(byte[] bytes)
    {
        return bytes.LongLength > FileSize.Limit.Bytes ? ReadStatus.TooLarge : ReadStatus.NotText;
    }

    /// <summary>
    /// Builds the loaded document from decoded text.
    /// </summary>
    /// <param name="real">The real file.</param>
    /// <param name="bytes">The bytes read.</param>
    /// <param name="decoded">The decoded text.</param>
    /// <returns>The document.</returns>
    private static LoadedDocument Load(DocumentPath real, byte[] bytes, DecodedText decoded)
    {
        DocumentText text = LineEndingCodec.Split(decoded.Raw);
        return new LoadedDocument
        {
            RealPath = real,
            Text = text.Text,
            Format = new TextFormat
            {
                Encoding = decoded.Encoding,
                ByteOrderMark = decoded.ByteOrderMark,
                LineEndings = text.LineEndings,
            },
            Hash = ContentHasher.Hash(bytes),
            ReadOnly = decoded.Lossy,
        };
    }

    /// <summary>
    /// Reads a file at its real location, refusing it when it is missing, too large or not text.
    /// </summary>
    /// <param name="real">The real file.</param>
    /// <param name="encoding">The encoding to read it in, or <see langword="null"/> to detect it.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The outcome.</returns>
    private async Task<ReadOutcome> ReadResolvedAsync(
        DocumentPath real,
        CodePage? encoding,
        CancellationToken cancellationToken)
    {
        IFileInfo file = this._fileSystem.FileInfo.New(real.Value);
        if (!file.Exists)
        {
            return new ReadOutcome { Status = ReadStatus.NotFound };
        }

        FileSize size = new FileSize(file.Length);
        if (size.Bytes > FileSize.Limit.Bytes)
        {
            return new ReadOutcome { Status = ReadStatus.TooLarge, Size = size };
        }

        byte[] bytes = await this.ReadBytesAsync(real, cancellationToken).ConfigureAwait(false);
        DecodedText? decoded = bytes.LongLength > FileSize.Limit.Bytes ? null : this._decoder.Decode(bytes, encoding);
        return decoded is null
            ? new ReadOutcome { Status = Refusal(bytes), Size = new FileSize(bytes.LongLength) }
            : new ReadOutcome { Status = ReadStatus.Loaded, Document = Load(real, bytes, decoded), Size = size };
    }

    /// <summary>
    /// Reads every byte of a file while letting other programs keep writing or deleting it.
    /// </summary>
    /// <param name="real">The real file.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The bytes.</returns>
    private async Task<byte[]> ReadBytesAsync(DocumentPath real, CancellationToken cancellationToken)
    {
        FileShare share = FileShare.ReadWrite | FileShare.Delete;
        using (Stream stream = this._fileSystem.FileStream.New(real.Value, FileMode.Open, FileAccess.Read, share))
        {
            using (MemoryStream buffer = new MemoryStream())
            {
                await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
                return buffer.ToArray();
            }
        }
    }

    #endregion
}
