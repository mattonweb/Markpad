namespace Markpad.Adapter.Documents.Services;

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Configuration;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Entities;
using Microsoft.Extensions.Logging;

/// <summary>
/// Keeps the tab list in <c>session.json</c> and each tab's unsaved text in <c>tabs/&lt;TabId&gt;.json</c>, inside
/// the session folder (docs/SDD.md section 5.6). A missing or damaged file reads as nothing, never as an error.
/// </summary>
internal sealed class SessionStore : ISessionStore
{
    /// <summary>
    /// The tab list's file name.
    /// </summary>
    private const string SessionFileName = "session.json";

    /// <summary>
    /// The folder, inside the session folder, that holds each tab's unsaved text.
    /// </summary>
    private const string TextFolderName = "tabs";

    #region Private Fields

    /// <summary>
    /// The file system the store is on.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Writes the store's files atomically.
    /// </summary>
    private readonly AtomicFileWriter _writer;

    /// <summary>
    /// The adapter's options, which name the session folder.
    /// </summary>
    private readonly DocumentsOptions _options;

    /// <summary>
    /// The log, which records a store file that could not be read or written, since that loses tabs at the next start.
    /// </summary>
    private readonly ILogger<SessionStore> _logger;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="SessionStore"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system the store is on.</param>
    /// <param name="writer">Writes the store's files atomically.</param>
    /// <param name="options">The adapter's options, which name the session folder.</param>
    /// <param name="logger">The log.</param>
    public SessionStore(
        IFileSystem fileSystem,
        AtomicFileWriter writer,
        DocumentsOptions options,
        ILogger<SessionStore> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        this._fileSystem = fileSystem;
        this._writer = writer;
        this._options = options;
        this._logger = logger;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public async Task<SessionState> ReadSessionAsync(CancellationToken cancellationToken = default)
    {
        SessionFile? file = await this.ReadJsonAsync<SessionFile>(this.SessionPath(), cancellationToken)
            .ConfigureAwait(false);
        try
        {
            return file is null ? SessionState.Empty : SessionFiles.ToState(file);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            this._logger.LogWarning(exception, "The kept tabs are not valid, so Markpad starts with none.");
            return SessionState.Empty;
        }
    }

    /// <inheritdoc/>
    public Task<bool> WriteSessionAsync(SessionState session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        return this.WriteJsonAsync(this.SessionPath(), SessionFiles.ToSessionFile(session), cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<UnsavedText?> ReadTextAsync(TabId tab, CancellationToken cancellationToken = default)
    {
        TextFile? file = await this.ReadJsonAsync<TextFile>(this.TextPath(tab), cancellationToken)
            .ConfigureAwait(false);
        try
        {
            return file is null ? null : SessionFiles.ToText(file);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            this._logger.LogWarning(exception, "A kept tab's unsaved text is not valid, so it is lost.");
            return null;
        }
    }

    /// <inheritdoc/>
    public Task<bool> WriteTextAsync(TabId tab, UnsavedText text, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        return this.WriteJsonAsync(this.TextPath(tab), SessionFiles.ToTextFile(text), cancellationToken);
    }

    /// <inheritdoc/>
    public void DeleteText(TabId tab)
    {
        this.DeleteQuietly(this.TextPath(tab));
    }

    /// <inheritdoc/>
    public void RemoveOrphans(SessionState session)
    {
        ArgumentNullException.ThrowIfNull(session);
        string folder = this.TextFolder();
        if (!this._fileSystem.Directory.Exists(folder))
        {
            return;
        }

        HashSet<string> kept = session.Tabs
            .Select(tab => this.TextPath(tab.Id))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (string orphan in this._fileSystem.Directory.GetFiles(folder).Where(path => !kept.Contains(path)))
        {
            this.DeleteQuietly(orphan);
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gets the tab list's path.
    /// </summary>
    /// <returns>The path.</returns>
    private string SessionPath()
    {
        return this._fileSystem.Path.Combine(this._options.SessionFolder.Value, SessionFileName);
    }

    /// <summary>
    /// Gets the folder that holds each tab's unsaved text.
    /// </summary>
    /// <returns>The folder's path.</returns>
    private string TextFolder()
    {
        return this._fileSystem.Path.Combine(this._options.SessionFolder.Value, TextFolderName);
    }

    /// <summary>
    /// Gets the path of a tab's unsaved text.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The path.</returns>
    private string TextPath(TabId tab)
    {
        return this._fileSystem.Path.Combine(this.TextFolder(), tab + ".json");
    }

    /// <summary>
    /// Reads and deserializes one of the store's files.
    /// </summary>
    /// <typeparam name="T">The file's type.</typeparam>
    /// <param name="path">The file's path.</param>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The file, or <see langword="null"/> when it is missing, unreadable or not valid.</returns>
    private async Task<T?> ReadJsonAsync<T>(string path, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            using (Stream stream = this._fileSystem.FileStream.New(path, FileMode.Open, FileAccess.Read))
            {
                return await JsonSerializer.DeserializeAsync<T>(stream, SessionFiles.Json, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            // Nothing kept yet, which is no problem.
            return null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            this._logger.LogWarning(exception, "Could not read {Path}.", path);
            return null;
        }
    }

    /// <summary>
    /// Serializes and writes one of the store's files atomically, creating its folder when needed.
    /// </summary>
    /// <typeparam name="T">The file's type.</typeparam>
    /// <param name="path">The file's path.</param>
    /// <param name="file">The file's content.</param>
    /// <param name="cancellationToken">A token that cancels the write before the file is replaced.</param>
    /// <returns><see langword="true"/> when the file is written.</returns>
    private async Task<bool> WriteJsonAsync<T>(string path, T file, CancellationToken cancellationToken)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(file, SessionFiles.Json);
        try
        {
            this._fileSystem.Directory.CreateDirectory(this._fileSystem.Path.GetDirectoryName(path) ?? path);
            await this._writer.WriteAsync(path, bytes, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            this._logger.LogWarning(exception, "Could not write {Path}.", path);
            return false;
        }
    }

    /// <summary>
    /// Deletes a file, leaving it for the next start's orphan removal when it cannot be deleted now.
    /// </summary>
    /// <param name="path">The file's path.</param>
    private void DeleteQuietly(string path)
    {
        try
        {
            this._fileSystem.File.Delete(path);
        }
        catch (IOException)
        {
            // Left for RemoveOrphans at the next start.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }

    #endregion
}
