namespace Markpad.Adapter.Settings.Services;

using System;
using System.IO;
using System.IO.Abstractions;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Settings.Configuration;
using Markpad.Adapter.Settings.Contracts;
using Microsoft.Extensions.Logging;

/// <summary>
/// Reads and writes <c>settings.json</c>, and holds the settings in effect. The file must be strict JSON: a file
/// with comments, trailing commas or anything else JSON does not allow is unreadable, and is never written over.
/// </summary>
internal sealed class SettingsStore : ISettingsStore
{
    /// <summary>
    /// The settings file's name.
    /// </summary>
    public const string FileName = "settings.json";

    #region Private Fields

    /// <summary>
    /// The file system.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// The folder the file lives in and the schema it names.
    /// </summary>
    private readonly SettingsOptions _options;

    /// <summary>
    /// Writes the file beside itself, then moves it into place.
    /// </summary>
    private readonly PendingFileWriter _writer;

    /// <summary>
    /// The log, which records why the settings file could not be read; the notice says only that it was not.
    /// </summary>
    private readonly ILogger<SettingsStore> _logger;

    /// <summary>
    /// Guards <see cref="_current"/>.
    /// </summary>
    private readonly Lock _gate = new Lock();

    /// <summary>
    /// The settings in effect.
    /// </summary>
    private AppSettings _current = AppSettings.Default;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsStore"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    /// <param name="options">The folder the file lives in and the schema it names.</param>
    /// <param name="writer">Writes the file beside itself, then moves it into place.</param>
    /// <param name="logger">The log.</param>
    public SettingsStore(
        IFileSystem fileSystem,
        SettingsOptions options,
        PendingFileWriter writer,
        ILogger<SettingsStore> logger)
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

    #region Events

    /// <inheritdoc/>
    public event EventHandler? Changed;

    #endregion

    #region Properties

    /// <inheritdoc/>
    public AppSettings Current
    {
        get
        {
            lock (this._gate)
            {
                return this._current;
            }
        }
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public SettingsLoad Load()
    {
        JsonObject? file = this.ReadFile(out bool unreadable);
        SettingsLoad load = file is null
            ? new SettingsLoad { Settings = AppSettings.Default, Issues = [], Unreadable = unreadable }
            : SettingsParser.Parse(file);
        lock (this._gate)
        {
            this._current = load.Settings;
        }

        return load;
    }

    /// <inheritdoc/>
    public async Task<SettingsSaveStatus> SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        JsonObject? file = this.ReadFile(out bool unreadable);
        if (unreadable)
        {
            return SettingsSaveStatus.Unreadable;
        }

        string text = SettingsWriter.Write(file ?? new JsonObject(), settings, this._options.SchemaAddress);
        bool written = await this._writer
            .WriteAsync(this._options.SettingsFolder, FileName, text, cancellationToken)
            .ConfigureAwait(false);
        if (!written)
        {
            return SettingsSaveStatus.Failed;
        }

        lock (this._gate)
        {
            this._current = settings;
        }

        this.Changed?.Invoke(this, EventArgs.Empty);
        return SettingsSaveStatus.Saved;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Reads the settings file's object.
    /// </summary>
    /// <param name="unreadable">
    /// Set to <see langword="true"/> when the file is there but cannot be read, or is not a JSON object.
    /// </param>
    /// <returns>The object, or <see langword="null"/> when there is no file or it is unreadable.</returns>
    private JsonObject? ReadFile(out bool unreadable)
    {
        string path = this._fileSystem.Path.Combine(this._options.SettingsFolder.Value, FileName);
        unreadable = false;
        if (!this._fileSystem.File.Exists(path))
        {
            return null;
        }

        JsonObject? file = this.Parse(path);
        unreadable = file is null;
        return file;
    }

    /// <summary>
    /// Parses the settings file.
    /// </summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The file's object, or <see langword="null"/> when it cannot be read or is not a JSON object.</returns>
    private JsonObject? Parse(string path)
    {
        try
        {
            if (JsonNode.Parse(this._fileSystem.File.ReadAllText(path)) is not JsonObject file)
            {
                return null;
            }

            // Reading the keys builds the object now, so a key written twice is found here rather than later.
            _ = file.Count;
            return file;
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or IOException
            or UnauthorizedAccessException)
        {
            this._logger.LogWarning(exception, "Could not read {Path}.", path);
            return null;
        }
    }

    #endregion
}
