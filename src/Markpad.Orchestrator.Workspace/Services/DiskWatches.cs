namespace Markpad.Orchestrator.Workspace.Services;

using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Keeps one watch on each open tab's file, and stops it when the tab closes or shows another file.
/// </summary>
internal sealed class DiskWatches : IDisposable
{
    #region Private Fields

    /// <summary>
    /// Watches files.
    /// </summary>
    private readonly IDocumentWatcher _watcher;

    /// <summary>
    /// The watch on each tab's file.
    /// </summary>
    private readonly ConcurrentDictionary<TabId, IDisposable> _watches = new ConcurrentDictionary<TabId, IDisposable>();

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DiskWatches"/> class.
    /// </summary>
    /// <param name="watcher">Watches files.</param>
    public DiskWatches(IDocumentWatcher watcher)
    {
        ArgumentNullException.ThrowIfNull(watcher);
        this._watcher = watcher;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Watches a tab's file, replacing any earlier watch for the tab.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="path">The file's real path.</param>
    /// <param name="onChange">Called with each change.</param>
    public void Start(TabId tab, DocumentPath path, Func<DiskChange, Task> onChange)
    {
        this.Stop(tab);
        IDisposable watch = this._watcher.Watch(path, onChange);
        this._watches.AddOrUpdate(tab, watch, (_, earlier) => Replace(earlier, watch));
    }

    /// <summary>
    /// Stops watching a tab's file.
    /// </summary>
    /// <param name="tab">The tab.</param>
    public void Stop(TabId tab)
    {
        if (this._watches.TryRemove(tab, out IDisposable? watch))
        {
            watch.Dispose();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (TabId tab in this._watches.Keys)
        {
            this.Stop(tab);
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Stops a watch that another replaces.
    /// </summary>
    /// <param name="earlier">The earlier watch.</param>
    /// <param name="watch">The new watch.</param>
    /// <returns>The watch to keep.</returns>
    private static IDisposable Replace(IDisposable earlier, IDisposable watch)
    {
        earlier.Dispose();
        return watch;
    }

    #endregion
}
