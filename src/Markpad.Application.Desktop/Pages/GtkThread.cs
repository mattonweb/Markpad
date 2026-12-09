namespace Markpad.Application.Desktop.Pages;

using System;
using System.Collections.Concurrent;
using System.Runtime.Versioning;
using System.Threading.Tasks;

/// <summary>
/// Runs code on the thread GTK runs on. On Linux, Avalonia's WebView runs GTK and WebKit on a thread of their own,
/// apart from the window's, and GTK may only be called from that thread. Each call queues its work and asks GLib's
/// default main context, which that thread runs, to run the next piece; so the work runs in the order it was queued.
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed class GtkThread
{
    /// <summary>
    /// The work queued and not yet run.
    /// </summary>
    private readonly ConcurrentQueue<Action> _queue = new ConcurrentQueue<Action>();

    /// <summary>
    /// Runs the next piece of work; kept in a field so the delegate GLib calls is not collected.
    /// </summary>
    private readonly GtkNative.SourceCallback _runNext;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="GtkThread"/> class.
    /// </summary>
    public GtkThread()
    {
        this._runNext = this.RunNext;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Runs work on GTK's thread.
    /// </summary>
    /// <param name="work">The work.</param>
    /// <returns>A task that completes when the work has run, and fails as the work did.</returns>
    public Task InvokeAsync(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        TaskCompletionSource done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        this._queue.Enqueue(() => Run(work, done));
        GtkNative.GMainContextInvoke(IntPtr.Zero, this._runNext, IntPtr.Zero);
        return done.Task;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Runs one piece of work and completes its task, passing on what it threw to the caller that waits.
    /// </summary>
    /// <param name="work">The work.</param>
    /// <param name="done">Completes when the work has run.</param>
    private static void Run(Action work, TaskCompletionSource done)
    {
        try
        {
            work();
            done.SetResult();
        }
#pragma warning disable CA1031 // Boundary: GTK's thread must not end; the caller that waits gets the exception.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            done.SetException(exception);
        }
    }

    /// <summary>
    /// Runs the next piece of work, on GTK's thread.
    /// </summary>
    /// <param name="data">Unused.</param>
    /// <returns>0, so GLib does not call it again for this request.</returns>
    private int RunNext(IntPtr data)
    {
        if (this._queue.TryDequeue(out Action? work))
        {
            work();
        }

        return 0;
    }

    #endregion Private Methods
}
