namespace Markpad.Adapter.Settings.Services;

using System;
using System.Collections.Immutable;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Settings.Configuration;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Settings.Entities;

/// <summary>
/// Reads and writes <c>state.json</c>. A missing, unreadable or malformed file reads as
/// <see cref="AppState.Empty"/>, so a damaged state file costs the recent-files list and nothing else.
/// </summary>
internal sealed class AppStateStore : IAppStateStore
{
    /// <summary>
    /// The state file's name.
    /// </summary>
    private const string StateFileName = "state.json";

    /// <summary>
    /// What the file being written is called until it replaces the state file.
    /// </summary>
    private const string PendingFileName = "state.json.pending";

    /// <summary>
    /// The state file's JSON: camel-case names, indented so a person can read it.
    /// </summary>
    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    #region Private Fields

    /// <summary>
    /// The file system.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// The folder the state file lives in.
    /// </summary>
    private readonly SettingsOptions _options;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="AppStateStore"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    /// <param name="options">The folder the state file lives in.</param>
    public AppStateStore(IFileSystem fileSystem, SettingsOptions options)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(options);
        this._fileSystem = fileSystem;
        this._options = options;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public async Task<AppState> ReadAsync(CancellationToken cancellationToken = default)
    {
        StateFile? file = await this.ReadFileAsync(cancellationToken).ConfigureAwait(false);
        if (file is null || file.RecentFiles.IsDefault)
        {
            return AppState.Empty;
        }

        ImmutableArray<RecentFile> recent = file.RecentFiles
            .Where(IsFullPath)
            .Select(path => new RecentFile(path!))
            .ToImmutableArray();
        return new AppState { RecentFiles = recent };
    }

    /// <inheritdoc/>
    public async Task<bool> WriteAsync(AppState state, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(state);
        StateFile file = new StateFile
        {
            Format = StateFile.CurrentFormat,
            RecentFiles = state.RecentFiles.Select(recent => (string?)recent.Value).ToImmutableArray(),
        };
        string pending = this.PathOf(PendingFileName);
        try
        {
            this._fileSystem.Directory.CreateDirectory(this._options.StateFolder.Value);
            await this.WritePendingAsync(pending, file, cancellationToken).ConfigureAwait(false);
            this._fileSystem.File.Move(pending, this.PathOf(StateFileName), overwrite: true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gets whether a recorded path can be a recent file.
    /// </summary>
    /// <param name="path">The path, as the file holds it.</param>
    /// <returns><see langword="true"/> for a fully qualified path.</returns>
    private static bool IsFullPath(string? path)
    {
        return !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path);
    }

    /// <summary>
    /// Gets the path of a file in the state folder.
    /// </summary>
    /// <param name="name">The file's name.</param>
    /// <returns>The path.</returns>
    private string PathOf(string name)
    {
        return this._fileSystem.Path.Combine(this._options.StateFolder.Value, name);
    }

    /// <summary>
    /// Reads and parses the state file.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The file, or <see langword="null"/> when it is missing, unreadable or malformed.</returns>
    private async Task<StateFile?> ReadFileAsync(CancellationToken cancellationToken)
    {
        try
        {
            using (Stream stream = this._fileSystem.FileStream.New(
                this.PathOf(StateFileName),
                FileMode.Open,
                FileAccess.Read))
            {
                return await JsonSerializer.DeserializeAsync<StateFile>(stream, Json, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        catch (JsonException)
        {
            return null;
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

    /// <summary>
    /// Writes the pending file that then replaces the state file.
    /// </summary>
    /// <param name="pending">The pending file's path.</param>
    /// <param name="file">The state.</param>
    /// <param name="cancellationToken">A token that cancels the write.</param>
    /// <returns>A task that completes when the pending file is closed.</returns>
    private async Task WritePendingAsync(string pending, StateFile file, CancellationToken cancellationToken)
    {
        using (Stream stream = this._fileSystem.FileStream.New(pending, FileMode.Create, FileAccess.Write))
        {
            await JsonSerializer.SerializeAsync(stream, file, Json, cancellationToken).ConfigureAwait(false);
        }
    }

    #endregion
}
