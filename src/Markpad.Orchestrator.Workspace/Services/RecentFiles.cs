namespace Markpad.Orchestrator.Workspace.Services;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Keeps the recent-files list and writes it to the app state after each change, one write at a time and in order.
/// Paths compare without regard to case, as Windows compares them.
/// </summary>
internal sealed class RecentFiles : IRecentFiles
{
    /// <summary>
    /// How many files the list keeps (PRD OPEN-5).
    /// </summary>
    public const int Capacity = 10;

    #region Private Fields

    /// <summary>
    /// Guards the list and the write chain.
    /// </summary>
    private readonly Lock _gate = new Lock();

    /// <summary>
    /// Keeps the list between runs.
    /// </summary>
    private readonly IAppStateStore _store;

    /// <summary>
    /// The files, most recent first.
    /// </summary>
    private ImmutableArray<DocumentPath> _files = [];

    /// <summary>
    /// The last write, which the next one waits for.
    /// </summary>
    private Task _write = Task.CompletedTask;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RecentFiles"/> class.
    /// </summary>
    /// <param name="store">Keeps the list between runs.</param>
    public RecentFiles(IAppStateStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        this._store = store;
    }

    #endregion

    #region Events

    /// <inheritdoc/>
    public event EventHandler? Changed;

    #endregion

    #region Properties

    /// <inheritdoc/>
    public ImmutableArray<DocumentPath> Files
    {
        get
        {
            lock (this._gate)
            {
                return this._files;
            }
        }
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        AppState state = await this._store.ReadAsync(cancellationToken).ConfigureAwait(false);
        lock (this._gate)
        {
            this._files = Limit(this._files.Concat(state.RecentFiles.Select(file => new DocumentPath(file.Value))));
        }

        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Puts a file at the front of the list, and writes the list.
    /// </summary>
    /// <param name="path">The file.</param>
    public void Add(DocumentPath path)
    {
        lock (this._gate)
        {
            this._files = Limit(this._files.Where(file => !Same(file, path)).Prepend(path));
            this.QueueWrite();
        }

        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Takes a file off the list, if it is there, and writes the list.
    /// </summary>
    /// <param name="path">The file.</param>
    public void Remove(DocumentPath path)
    {
        lock (this._gate)
        {
            if (!this._files.Any(file => Same(file, path)))
            {
                return;
            }

            this._files = this._files.Where(file => !Same(file, path)).ToImmutableArray();
            this.QueueWrite();
        }

        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Waits for the list's pending writes.
    /// </summary>
    /// <returns>A task that completes when the last write has.</returns>
    public Task FlushAsync()
    {
        lock (this._gate)
        {
            return this._write;
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gets whether two paths name the same file, as Windows compares them.
    /// </summary>
    /// <param name="first">One path.</param>
    /// <param name="second">The other.</param>
    /// <returns><see langword="true"/> when they are equal without regard to case.</returns>
    private static bool Same(DocumentPath first, DocumentPath second)
    {
        return string.Equals(first.Value, second.Value, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Drops repeated files, keeping each one's first place, and keeps the first <see cref="Capacity"/>.
    /// </summary>
    /// <param name="files">The files, most recent first.</param>
    /// <returns>The list.</returns>
    private static ImmutableArray<DocumentPath> Limit(IEnumerable<DocumentPath> files)
    {
        return files
            .DistinctBy(file => file.Value, StringComparer.OrdinalIgnoreCase)
            .Take(Capacity)
            .ToImmutableArray();
    }

    /// <summary>
    /// Writes the list once the previous write is done. Called inside the gate.
    /// </summary>
    private void QueueWrite()
    {
        AppState state = new AppState
        {
            RecentFiles = this._files.Select(file => new RecentFile(file.Value)).ToImmutableArray(),
        };
        this._write = this._write
            .ContinueWith(
                _ => this._store.WriteAsync(state),
                CancellationToken.None,
                TaskContinuationOptions.None,
                TaskScheduler.Default)
            .Unwrap();
    }

    #endregion
}
