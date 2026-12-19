namespace Markpad.Application.Desktop.Views;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.ViewModels;

/// <summary>
/// Markpad's open windows, in the order they were last used, and the quit under way, if any (PRD TAB-4).
/// </summary>
internal sealed class OpenWindows
{
    /// <summary>
    /// The open windows, the one used last at the end.
    /// </summary>
    private readonly List<MainWindow> _windows = [];

    /// <summary>
    /// The quit under way or finished, or <see langword="null"/> before any.
    /// </summary>
    private Task<bool>? _quitting;

    #region Properties

    /// <summary>
    /// Gets how many windows are open.
    /// </summary>
    public int Count => this._windows.Count;

    /// <summary>
    /// Gets the window used last, or <see langword="null"/> when none is open.
    /// </summary>
    public MainWindow? LastUsed => this._windows.LastOrDefault();

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Gets a window's view model.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The view model.</returns>
    public static MainWindowViewModel ViewModelOf(MainWindow window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return window.DataContext as MainWindowViewModel
            ?? throw new InvalidOperationException("A Markpad window has no view model.");
    }

    /// <summary>
    /// Lists the open windows, the one used last at the end.
    /// </summary>
    /// <returns>The windows.</returns>
    public MainWindow[] InUseOrder()
    {
        return [.. this._windows];
    }

    /// <summary>
    /// Adds a window that opened, as the one used last.
    /// </summary>
    /// <param name="window">The window.</param>
    public void Add(MainWindow window)
    {
        this._windows.Add(window);
    }

    /// <summary>
    /// Forgets a window that closed.
    /// </summary>
    /// <param name="window">The window.</param>
    public void Remove(MainWindow window)
    {
        this._windows.Remove(window);
    }

    /// <summary>
    /// Makes an open window the one used last.
    /// </summary>
    /// <param name="window">The window.</param>
    public void Use(MainWindow window)
    {
        if (this._windows.Remove(window))
        {
            this._windows.Add(window);
        }
    }

    /// <summary>
    /// Finds the window that holds a tab.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The window, or <see langword="null"/> when no window holds it.</returns>
    public MainWindow? Holding(TabId tab)
    {
        return this._windows.Find(window => ViewModelOf(window).TabStrip.Find(tab) is not null);
    }

    /// <summary>
    /// Finds the window, other than one, whose tab strip a screen point is over; the one used last when several are.
    /// </summary>
    /// <param name="point">The point, in screen pixels.</param>
    /// <param name="except">The window to leave out, which the tab came from.</param>
    /// <returns>The window, or <see langword="null"/> when the point is over no other window's tab strip.</returns>
    public MainWindow? WithTabsAt(PixelPoint point, MainWindow except)
    {
        return this._windows.FindLast(window => window != except && TabDragging.IsOver(window.Tabs, point));
    }

    /// <summary>
    /// Starts quitting, or gives the quit under way: every window asks to quit at once when Markpad shuts down.
    /// </summary>
    /// <param name="quit">Starts the quit.</param>
    /// <returns>The quit, which completes with whether Markpad quits.</returns>
    public Task<bool> QuitOnce(Func<Task<bool>> quit)
    {
        ArgumentNullException.ThrowIfNull(quit);
        if (this._quitting is not { IsCompleted: false } running)
        {
            running = quit();
            this._quitting = running;
        }

        return running;
    }

    #endregion Public Methods
}
