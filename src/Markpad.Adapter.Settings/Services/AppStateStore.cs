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
using Microsoft.Extensions.Logging;

/// <summary>
/// Reads and writes <c>state.json</c>. A missing, unreadable or malformed file reads as
/// <see cref="AppState.Empty"/>, so a damaged state file costs the recent-files list and the outline's layout and
/// nothing else. Updates run one at a time.
/// </summary>
internal sealed class AppStateStore : IAppStateStore, IDisposable
{
    /// <summary>
    /// The state file's name.
    /// </summary>
    private const string StateFileName = "state.json";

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

    /// <summary>
    /// Writes the file beside itself, then moves it into place.
    /// </summary>
    private readonly PendingFileWriter _writer;

    /// <summary>
    /// The log, which records a state file that could not be read; Markpad then starts without the recent files.
    /// </summary>
    private readonly ILogger<AppStateStore> _logger;

    /// <summary>
    /// Lets one update read, change and write the file at a time.
    /// </summary>
    private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="AppStateStore"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    /// <param name="options">The folder the state file lives in.</param>
    /// <param name="writer">Writes the file beside itself, then moves it into place.</param>
    /// <param name="logger">The log.</param>
    public AppStateStore(
        IFileSystem fileSystem,
        SettingsOptions options,
        PendingFileWriter writer,
        ILogger<AppStateStore> logger)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(logger);
        this._fileSystem = fileSystem;
        this._options = options;
        this._writer = writer;
        this._logger = logger;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public async Task<AppState> ReadAsync(CancellationToken cancellationToken = default)
    {
        StateFile? file = await this.ReadFileAsync(cancellationToken).ConfigureAwait(false);
        if (file is null)
        {
            return AppState.Empty;
        }

        ImmutableArray<RecentFile> recent = file.RecentFiles.IsDefault
            ? []
            : file.RecentFiles.Where(IsFullPath).Select(path => new RecentFile(path!)).ToImmutableArray();
        return new AppState { RecentFiles = recent, Outline = OutlineOf(file.Outline), Zoom = ZoomOf(file.Zoom) };
    }

    /// <inheritdoc/>
    public async Task<bool> UpdateAsync(Func<AppState, AppState> change, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(change);
        await this._gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            AppState state = change(await this.ReadAsync(cancellationToken).ConfigureAwait(false));
            StateFile file = new StateFile
            {
                Format = StateFile.CurrentFormat,
                RecentFiles = state.RecentFiles.Select(recent => (string?)recent.Value).ToImmutableArray(),
                Outline = new OutlineEntry { Shown = state.Outline.Shown, Width = state.Outline.Width.Pixels },
                Zoom = state.Zoom.Percent,
            };
            string text = JsonSerializer.Serialize(file, Json);
            return await this._writer
                .WriteAsync(this._options.StateFolder, StateFileName, text, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            this._gate.Release();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this._gate.Dispose();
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
    /// Gets the outline's layout from the file's entry, with the default for each value it lacks or cannot use.
    /// </summary>
    /// <param name="entry">The entry, or <see langword="null"/> when the file has none.</param>
    /// <returns>The layout.</returns>
    private static OutlineLayout OutlineOf(OutlineEntry? entry)
    {
        double width = entry?.Width ?? OutlineWidth.Default.Pixels;
        bool usable = double.IsFinite(width);
        return new OutlineLayout
        {
            Shown = entry?.Shown ?? OutlineLayout.Default.Shown,
            Width = usable
                ? new OutlineWidth(Math.Clamp(width, OutlineWidth.Narrowest, OutlineWidth.Widest))
                : OutlineWidth.Default,
        };
    }

    /// <summary>
    /// Gets the zoom level from the file's entry: the normal size when it has none, and the nearest level kept for
    /// one out of range, which a file edited by hand can hold.
    /// </summary>
    /// <param name="percent">The entry, or <see langword="null"/> when the file has none.</param>
    /// <returns>The zoom level.</returns>
    private static ZoomLevel ZoomOf(int? percent)
    {
        return percent is null
            ? ZoomLevel.Default
            : new ZoomLevel(Math.Clamp(percent.Value, ZoomLevel.Smallest, ZoomLevel.Largest));
    }

    /// <summary>
    /// Reads and parses the state file.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>The file, or <see langword="null"/> when it is missing, unreadable or malformed.</returns>
    private async Task<StateFile?> ReadFileAsync(CancellationToken cancellationToken)
    {
        string path = this._fileSystem.Path.Combine(this._options.StateFolder.Value, StateFileName);
        try
        {
            using (Stream stream = this._fileSystem.FileStream.New(path, FileMode.Open, FileAccess.Read))
            {
                return await JsonSerializer.DeserializeAsync<StateFile>(stream, Json, cancellationToken)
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

    #endregion
}
