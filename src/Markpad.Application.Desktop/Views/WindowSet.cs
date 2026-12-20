namespace Markpad.Application.Desktop.Views;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.Services;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Markpad's windows (PRD TAB-4). A tab dragged out of its window opens in a window of its own, and a tab dropped on
/// another window's tab strip moves there; a window left with no tab closes while another is open. Closing one of
/// several windows closes its tabs; closing the last, or Restart to update, quits, keeping every window's tabs for
/// the next start in one window. Every window shares the workspace: each shows some of its tabs, and the workspace
/// keeps them in one order, window after window, with the selected tab of the window used last.
/// </summary>
internal sealed class WindowSet
{
    /// <summary>
    /// How far left of the pointer, in pixels at 100 percent, a new window's left edge goes, so the tab is under it.
    /// </summary>
    private const int GrabX = 120;

    /// <summary>
    /// How far above the pointer, in pixels at 100 percent, a new window's top edge goes.
    /// </summary>
    private const int GrabY = 20;

    /// <summary>
    /// The app's services.
    /// </summary>
    private readonly ServiceProvider _services;

    /// <summary>
    /// The open windows.
    /// </summary>
    private readonly OpenWindows _windows = new OpenWindows();

    /// <summary>
    /// Whether the user chose Restart to update in a window that has closed.
    /// </summary>
    private bool _restarts;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowSet"/> class.
    /// </summary>
    /// <param name="services">The app's services.</param>
    public WindowSet(ServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        this._services = services;
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the window used last, where files from Explorer and later starts open, or <see langword="null"/> when
    /// none is open.
    /// </summary>
    public MainWindow? LastUsed => this._windows.LastUsed;

    /// <summary>
    /// Gets a value indicating whether the user chose Restart to update in any window, open or closed since, so
    /// Markpad starts again once the update has installed.
    /// </summary>
    public bool RestartsAfterQuit => this._restarts
        || this._windows.InUseOrder().Any(static window => UpdatesOf(window).RestartsAfterQuit);

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Opens a window, not yet shown, with no tab.
    /// </summary>
    /// <returns>The window.</returns>
    public MainWindow Open()
    {
        IWorkspace workspace = new WindowWorkspace(this._services.GetRequiredService<IWorkspace>(), this.Arrange);
        MainWindow window = WindowBuilder.Create(this._services, workspace);
        MainWindowViewModel viewModel = OpenWindows.ViewModelOf(window);
        window.Activated += (_, _) => this.OnActivated(window);
        window.Closed += (_, _) => this.OnClosed(window);
        window.CloseHandler = reason => this.CloseAsync(window, reason);
        window.QuitRequested += (_, _) => _ = this.QuitAsync(null);
        window.TabDropped += (sender, drop) => _ = this.DropAsync(window, drop);
        viewModel.TabStrip.ShowElsewhere = this.ShowElsewhere;
        viewModel.TabStrip.UntitledEverywhere = this.UntitledEverywhere;
        viewModel.TabStrip.PropertyChanged += (_, e) => this.CloseIfEmpty(window, e);
        this._windows.Add(window);
        return window;
    }

    /// <summary>
    /// Checks for an update when the setting allows it, in the window used last, which shows the notice.
    /// </summary>
    /// <returns>A task that completes when the check has finished, or at once when no window is open.</returns>
    public Task CheckForUpdatesAsync()
    {
        return this.LastUsed is { } window ? UpdatesOf(window).CheckQuietlyAsync() : Task.CompletedTask;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Brings a window to the front, restoring it when it is minimized.
    /// </summary>
    /// <param name="window">The window.</param>
    private static void Bring(MainWindow window)
    {
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
    }

    /// <summary>
    /// Gets a window's updates: its Check for updates, its notice of a ready update, and its Restart to update.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The window's updates.</returns>
    private static UpdatesViewModel UpdatesOf(MainWindow window)
    {
        return OpenWindows.ViewModelOf(window).Menu.Updates;
    }

    /// <summary>
    /// Tells whether a screen point is inside a window.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="point">The point, in screen pixels.</param>
    /// <returns><see langword="true"/> when the point is inside the window's frame.</returns>
    private static bool Contains(MainWindow window, PixelPoint point)
    {
        PixelSize size = PixelSize.FromSize(window.ClientSize, window.RenderScaling);
        return new PixelRect(window.Position, size).Contains(point);
    }

    /// <summary>
    /// Moves a tab from one window to another, open, at a place in the other window's tab strip, and brings that
    /// window to the front. The tab's text, its unsaved changes, its undo history and its Untitled number go with it.
    /// </summary>
    /// <param name="source">The window the tab leaves.</param>
    /// <param name="tab">The tab.</param>
    /// <param name="target">The window the tab joins.</param>
    /// <param name="place">Its place in the target's tab strip.</param>
    /// <returns>A task that completes when the target shows the tab.</returns>
    private static async Task MoveAsync(MainWindow source, TabViewModel tab, MainWindow target, int place)
    {
        MovedTab? moved = await OpenWindows.ViewModelOf(source).ReleaseAsync(tab).ConfigureAwait(true);
        if (moved is not null)
        {
            OpenWindows.ViewModelOf(target).Adopt(moved, place);
        }

        Bring(target);
    }

    /// <summary>
    /// Gives the workspace every window's tabs in order, the window used last at the end, and that window's selected
    /// tab, for the session store. Every window's tabs come back in one window at the next start.
    /// </summary>
    private void Arrange()
    {
        MainWindowViewModel[] windows = this._windows.InUseOrder().Select(OpenWindows.ViewModelOf).ToArray();
        ImmutableArray<TabId> order = windows.SelectMany(static window => window.TabStrip.Order).ToImmutableArray();
        TabId? selected = windows.LastOrDefault()?.TabStrip.SelectedTab?.Id;
        this._services.GetRequiredService<IWorkspace>().Arrange(order, selected);
    }

    /// <summary>
    /// Lists the numbers every window's untitled tabs show, so a new untitled tab takes one no window shows.
    /// </summary>
    /// <returns>The numbers.</returns>
    private IEnumerable<int> UntitledEverywhere()
    {
        return this._windows
            .InUseOrder()
            .SelectMany(static window => OpenWindows.ViewModelOf(window).TabStrip.UntitledNumbers());
    }

    /// <summary>
    /// Forgets a window that closed. Its choice of Restart to update holds for the quit; an update it still offered
    /// moves to the window used last, rather than waiting for the next start.
    /// </summary>
    /// <param name="window">The window.</param>
    private void OnClosed(MainWindow window)
    {
        this._windows.Remove(window);
        MainWindowViewModel viewModel = OpenWindows.ViewModelOf(window);
        this._restarts |= UpdatesOf(window).RestartsAfterQuit;
        if (viewModel.NoticeBar.HoldsUpdate && this.LastUsed is { } next)
        {
            _ = UpdatesOf(next).OfferReadyAsync();
        }
    }

    /// <summary>
    /// Makes a window the one used last, so its selected tab is the session's.
    /// </summary>
    /// <param name="window">The window.</param>
    private void OnActivated(MainWindow window)
    {
        this._windows.Use(window);
        this.Arrange();
    }

    /// <summary>
    /// Selects a tab in the window that holds it and brings that window to the front, as when a file open there is
    /// opened again from another window or from Explorer.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns><see langword="true"/> when a window holds the tab.</returns>
    private bool ShowElsewhere(TabId tab)
    {
        if (this._windows.Holding(tab) is not { } window)
        {
            return false;
        }

        TabStripViewModel strip = OpenWindows.ViewModelOf(window).TabStrip;
        strip.SelectedTab = strip.Find(tab);
        Bring(window);
        return true;
    }

    /// <summary>
    /// Closes a window whose last tab closed or moved away, while another window is open.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="e">The tab strip's change.</param>
    private void CloseIfEmpty(MainWindow window, PropertyChangedEventArgs e)
    {
        bool emptied = e.PropertyName == nameof(TabStripViewModel.HasTabs)
            && !OpenWindows.ViewModelOf(window).TabStrip.HasTabs;
        if (emptied && this._windows.Count > 1)
        {
            Dispatcher.UIThread.Post(window.CloseNow);
        }
    }

    /// <summary>
    /// Decides what closing a window does: when Markpad shuts down, or the window is the last, Markpad quits;
    /// otherwise the window's tabs close, asking about unsaved changes, and the window closes once they have.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="reason">Why the window closes.</param>
    /// <returns>A task that completes with whether the window may close.</returns>
    private Task<bool> CloseAsync(MainWindow window, WindowCloseReason reason)
    {
        bool shutsDown = reason is WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown;
        return shutsDown || this._windows.Count <= 1 ? this.QuitAsync(window) : CloseTabsAsync(window);

        static async Task<bool> CloseTabsAsync(MainWindow window)
        {
            MainWindowViewModel viewModel = OpenWindows.ViewModelOf(window);
            await viewModel.TabList.CloseAllCommand.ExecuteAsync(null).ConfigureAwait(true);
            return !viewModel.TabStrip.HasTabs;
        }
    }

    /// <summary>
    /// Quits Markpad: each window keeps its tabs, or asks about its unsaved ones when tabs are not kept, and then
    /// every window closes. A cancel in any window keeps every window open.
    /// </summary>
    /// <param name="closing">The window being closed, which closes itself; <see langword="null"/> closes them all.</param>
    /// <returns>A task that completes with whether Markpad quits.</returns>
    private Task<bool> QuitAsync(MainWindow? closing)
    {
        return this._windows.QuitOnce(async () =>
        {
            foreach (MainWindow window in this._windows.InUseOrder())
            {
                if (!await OpenWindows.ViewModelOf(window).QuitAsync().ConfigureAwait(true))
                {
                    return false;
                }
            }

            foreach (MainWindow window in this._windows.InUseOrder().Where(window => window != closing))
            {
                window.CloseNow();
            }

            return true;
        });
    }

    /// <summary>
    /// Acts on the end of a tab's drag: over another window's tab strip, the tab moves there; outside its own window,
    /// it opens in a new window where it was let go, unless it is the window's only tab.
    /// </summary>
    /// <param name="source">The window the tab was dragged in.</param>
    /// <param name="drop">The tab and where the drag ended.</param>
    /// <returns>A task that completes when the tab has moved, or at once when it stays.</returns>
    private async Task DropAsync(MainWindow source, TabDrop drop)
    {
        if (this._windows.WithTabsAt(drop.Point, source) is { } target)
        {
            await MoveAsync(source, drop.Tab, target, TabDragging.PlaceAt(target.Tabs, drop.Point)).ConfigureAwait(true);
            return;
        }

        bool alone = OpenWindows.ViewModelOf(source).TabStrip.Tabs.Count < 2;
        if (alone || Contains(source, drop.Point))
        {
            return;
        }

        await MoveAsync(source, drop.Tab, this.OpenBeside(source, drop.Point), 0).ConfigureAwait(true);
    }

    /// <summary>
    /// Opens a new window for a dragged tab, the size of the one it came from and with its outline and zoom, placed
    /// so the tab is under the pointer.
    /// </summary>
    /// <param name="source">The window the tab came from.</param>
    /// <param name="point">Where the drag ended, in screen pixels.</param>
    /// <returns>The new window, shown.</returns>
    private MainWindow OpenBeside(MainWindow source, PixelPoint point)
    {
        MainWindow window = this.Open();
        MainWindowViewModel viewModel = OpenWindows.ViewModelOf(window);
        ZoomLevel zoom = OpenWindows.ViewModelOf(source).Zoom.Level;
        double scaling = source.RenderScaling;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Position = new PixelPoint(point.X - (int)(GrabX * scaling), point.Y - (int)(GrabY * scaling));
        window.Width = source.Width;
        window.Height = source.Height;
        window.ApplyOutline(source.OutlineLayout);
        viewModel.Zoom.Restore(zoom);
        window.Page.ApplyZoom(zoom);
        window.Show();
        return window;
    }

    #endregion Private Methods
}
