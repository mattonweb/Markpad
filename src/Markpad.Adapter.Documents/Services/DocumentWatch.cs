namespace Markpad.Adapter.Documents.Services;

using System;
using System.IO;
using System.IO.Abstractions;
using System.Threading;

/// <summary>
/// One watched file: a file-system watcher on the file's folder, filtered to its name, whose events restart a
/// debounce timer. Disposing it stops both.
/// </summary>
internal sealed class DocumentWatch : IDisposable
{
    /// <summary>
    /// How long the file must be quiet before a change is reported (docs/SDD.md section 5.5).
    /// </summary>
    public static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(500);

    #region Private Fields

    /// <summary>
    /// The file-system watcher.
    /// </summary>
    private readonly IFileSystemWatcher _watcher;

    /// <summary>
    /// The debounce timer, which reports the change when it fires.
    /// </summary>
    private readonly ITimer _debounce;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentWatch"/> class and starts the watcher.
    /// </summary>
    /// <param name="watcher">The file-system watcher, filtered to the file.</param>
    /// <param name="debounce">The debounce timer, created stopped.</param>
    public DocumentWatch(IFileSystemWatcher watcher, ITimer debounce)
    {
        ArgumentNullException.ThrowIfNull(watcher);
        ArgumentNullException.ThrowIfNull(debounce);
        this._watcher = watcher;
        this._debounce = debounce;
        watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size;
        watcher.Changed += this.OnEvent;
        watcher.Created += this.OnEvent;
        watcher.Deleted += this.OnEvent;
        watcher.Renamed += this.OnEvent;
        watcher.Error += this.OnError;
        watcher.EnableRaisingEvents = true;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public void Dispose()
    {
        this._watcher.EnableRaisingEvents = false;
        this._watcher.Dispose();
        this._debounce.Dispose();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Restarts the debounce timer on any event for the file.
    /// </summary>
    /// <param name="sender">The watcher.</param>
    /// <param name="e">The event.</param>
    private void OnEvent(object sender, FileSystemEventArgs e)
    {
        this._debounce.Change(Debounce, Timeout.InfiniteTimeSpan);
    }

    /// <summary>
    /// Restarts the debounce timer when the watcher lost events, so the file is checked anyway.
    /// </summary>
    /// <param name="sender">The watcher.</param>
    /// <param name="e">The error.</param>
    private void OnError(object sender, ErrorEventArgs e)
    {
        this._debounce.Change(Debounce, Timeout.InfiniteTimeSpan);
    }

    #endregion
}
