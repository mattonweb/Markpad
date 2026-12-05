namespace Markpad.Adapter.Documents.Services;

using System;
using System.IO.Abstractions;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Watches open files and reports each change once the file has been quiet for 500 ms, read and hashed
/// (docs/SDD.md section 5.5).
/// </summary>
internal sealed class DocumentWatcher : IDocumentWatcher
{
    #region Private Fields

    /// <summary>
    /// The file system the files are on.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Reads a file after it changes.
    /// </summary>
    private readonly IDocumentStore _store;

    /// <summary>
    /// The clock the debounce timers run on.
    /// </summary>
    private readonly TimeProvider _clock;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentWatcher"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system the files are on.</param>
    /// <param name="store">Reads a file after it changes.</param>
    /// <param name="clock">The clock the debounce timers run on.</param>
    public DocumentWatcher(IFileSystem fileSystem, IDocumentStore store, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(clock);
        this._fileSystem = fileSystem;
        this._store = store;
        this._clock = clock;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public IDisposable Watch(DocumentPath path, Func<DiskChange, Task> onChange)
    {
        ArgumentNullException.ThrowIfNull(onChange);
        string folder = this._fileSystem.Path.GetDirectoryName(path.Value) ?? path.Value;
        string name = this._fileSystem.Path.GetFileName(path.Value);
        ITimer debounce = this._clock.CreateTimer(
            _ => this.Report(path, onChange),
            state: null,
            Timeout.InfiniteTimeSpan,
            Timeout.InfiniteTimeSpan);
        try
        {
            return new DocumentWatch(this._fileSystem.FileSystemWatcher.New(folder, name), debounce);
        }
        catch (ArgumentException)
        {
            debounce.Dispose();
            throw;
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Starts reading the file and reporting the change, from the debounce timer's callback.
    /// </summary>
    /// <param name="path">The file's real path.</param>
    /// <param name="onChange">Called with the change.</param>
    private void Report(DocumentPath path, Func<DiskChange, Task> onChange)
    {
        _ = this.ReportAsync(path, onChange);
    }

    /// <summary>
    /// Reads the file and reports the change. Read errors are part of the outcome, so only the callback can fail
    /// the task.
    /// </summary>
    /// <param name="path">The file's real path.</param>
    /// <param name="onChange">Called with the change.</param>
    /// <returns>A task that completes when the change has been reported.</returns>
    private async Task ReportAsync(DocumentPath path, Func<DiskChange, Task> onChange)
    {
        ReadOutcome outcome = await this._store.ReadAsync(path).ConfigureAwait(false);
        DiskChange? change = DiskChanges.From(path, outcome);
        if (change is not null)
        {
            await onChange(change).ConfigureAwait(false);
        }
    }

    #endregion
}
