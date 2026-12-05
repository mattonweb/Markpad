namespace Markpad.Test.Unit.Orchestrator.Workspace;

using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// A document watcher the tests drive: it remembers each watch and reports the changes a test raises.
/// </summary>
internal sealed class FakeDocumentWatcher : IDocumentWatcher
{
    #region Private Fields

    /// <summary>
    /// The callback of each watched file.
    /// </summary>
    private readonly ConcurrentDictionary<DocumentPath, Func<DiskChange, Task>> _watches =
        new ConcurrentDictionary<DocumentPath, Func<DiskChange, Task>>();

    #endregion Private Fields

    #region Public Methods

    /// <inheritdoc/>
    public IDisposable Watch(DocumentPath path, Func<DiskChange, Task> onChange)
    {
        this._watches[path] = onChange;
        return new Unwatch(() => this._watches.TryRemove(path, out _));
    }

    /// <summary>
    /// Gets a value indicating whether a file is watched.
    /// </summary>
    /// <param name="path">The file's real path.</param>
    /// <returns><see langword="true"/> when it is watched.</returns>
    public bool IsWatching(DocumentPath path)
    {
        return this._watches.ContainsKey(path);
    }

    /// <summary>
    /// Reports a change to a watched file.
    /// </summary>
    /// <param name="change">The change.</param>
    /// <returns>A task that completes when the workspace has handled it.</returns>
    public Task RaiseAsync(DiskChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        return this._watches.TryGetValue(change.Path, out Func<DiskChange, Task>? onChange)
            ? onChange(change)
            : Task.CompletedTask;
    }

    #endregion Public Methods

    /// <summary>
    /// Stops a fake watch when disposed.
    /// </summary>
    private sealed class Unwatch : IDisposable
    {
        /// <summary>
        /// Removes the watch.
        /// </summary>
        private readonly Action _stop;

        /// <summary>
        /// Initializes a new instance of the <see cref="Unwatch"/> class.
        /// </summary>
        /// <param name="stop">Removes the watch.</param>
        public Unwatch(Action stop)
        {
            this._stop = stop;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            this._stop();
        }
    }
}
