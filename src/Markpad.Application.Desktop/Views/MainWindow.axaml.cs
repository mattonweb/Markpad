namespace Markpad.Application.Desktop.Views;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Export.Contracts;

/// <summary>
/// The main window: a toolbar, the notice bar, the outline, and the document page. It provides the dialogs and the
/// hand-off to Windows that its view model asks for.
/// </summary>
internal sealed partial class MainWindow : Window, IWindowServices
{
    /// <summary>
    /// The most of the screen's working area the window takes when it first opens, so its title bar and edges stay
    /// on screen where they can be dragged.
    /// </summary>
    private const double ScreenShare = 0.9;

    /// <summary>
    /// The key of the maximize button's icon (Assets/Toolbar/WindowIcons.axaml).
    /// </summary>
    private const string MaximizeIconKey = "MaximizeIcon";

    /// <summary>
    /// The key of the icon the maximize button shows while the window is maximized.
    /// </summary>
    private const string RestoreIconKey = "RestoreIcon";

    /// <summary>
    /// The content grid's column that holds the outline, at the right of the document.
    /// </summary>
    private const int OutlineColumn = 2;

    /// <summary>
    /// The window's file dialogs.
    /// </summary>
    private readonly FilePickers _pickers;

    /// <summary>
    /// The quit the view model is running, which keeps the tabs or asks about unsaved ones; <see langword="null"/>
    /// while none is. The window closes once one completes, unless the user cancelled it.
    /// </summary>
    private Task<bool>? _quit;

    /// <summary>
    /// The outline's width, as the splitter last left it, given back when the outline is shown again.
    /// </summary>
    private GridLength _outlineWidth = new GridLength(OutlineWidth.Default.Pixels);

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow()
    {
        this.InitializeComponent();
        this._pickers = new FilePickers(this);
        TabDragging.Attach(
            this.Tabs,
            (tab, point) => this.TabDropped?.Invoke(this, new TabDrop { Tab = tab, Point = point }));
        this.Tabs.AddHandler(PointerReleasedEvent, this.OnTabReleased, RoutingStrategies.Bubble, true);
        this.AddHandler(KeyDownEvent, this.OnCtrlKey, RoutingStrategies.Tunnel, true);
        this.AddHandler(KeyUpEvent, this.OnCtrlKey, RoutingStrategies.Tunnel, true);
        TabListMenu.Attach(this.TabListButton);
        FormatMenus.Attach(this.EncodingButton, this.LineEndingButton);
        TableSizePicker.Attach(this.TableButton, this.Page.FocusPage);

        // Posted, since the list gives the focus to itself as it closes.
        this.TextStyles.DropDownClosed += (_, _) => Dispatcher.UIThread.Post(this.Page.FocusPage);
        this.OutlineSplitter.DragCompleted += (_, _) => this.OutlineLayoutChanged?.Invoke(this, EventArgs.Empty);
        this.FitToScreen();
    }

    #endregion Constructors

    #region Events

    /// <summary>
    /// Occurs when the user shows or hides the outline, or finishes dragging its edge.
    /// </summary>
    public event EventHandler? OutlineLayoutChanged;

    /// <summary>
    /// Occurs when a drag of one of the window's tabs ends, wherever it ends (PRD TAB-4).
    /// </summary>
    public event EventHandler<TabDrop>? TabDropped;

    /// <summary>
    /// Occurs when something in the window, such as Restart to update, asks Markpad to quit.
    /// </summary>
    public event EventHandler? QuitRequested;

    #endregion Events

    #region Properties

    /// <summary>
    /// Gets or sets what closing the window does, given why it closes: quit Markpad, or close only this window's tabs
    /// when other windows stay. It completes with whether the window may close. <see langword="null"/> quits.
    /// </summary>
    public Func<WindowCloseReason, Task<bool>>? CloseHandler { get; set; }

    /// <summary>
    /// Gets whether the outline is shown, and how wide it is or comes back.
    /// </summary>
    public OutlineLayout OutlineLayout
    {
        get
        {
            // The column's set width, which the splitter keeps in pixels; its measured width lags until layout runs.
            bool shown = this.OutlineList.IsVisible;
            ColumnDefinition outline = this.ContentGrid.ColumnDefinitions[OutlineColumn];
            GridLength column = shown ? outline.Width : this._outlineWidth;
            double width = column.IsAbsolute ? column.Value : outline.ActualWidth;
            double kept = Math.Clamp(double.IsFinite(width) ? width : 0, OutlineWidth.Narrowest, OutlineWidth.Widest);
            return new OutlineLayout { Shown = shown, Width = new OutlineWidth(kept) };
        }
    }

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Shows or hides the outline, at the width the layout gives, as the user last left it.
    /// </summary>
    /// <param name="layout">The layout.</param>
    public void ApplyOutline(OutlineLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        this._outlineWidth = new GridLength(layout.Width.Pixels);
        this.ShowOutline(layout.Shown);
    }

    /// <summary>
    /// Shows Windows' Open and Save dialogs from now on in place of Avalonia's, for Open, Insert image, Save As and the
    /// exports, so hidden folders show (PRD OPEN-12).
    /// </summary>
    /// <param name="open">The Open dialog.</param>
    /// <param name="save">The Save dialog.</param>
    public void UseWindowsDialogs(IOpenDialog open, ISaveDialog save)
    {
        this._pickers.UseWindowsDialogs(new WindowsDialogs(open, save));
    }

    /// <inheritdoc/>
    public Task<DocumentLocation?> PickDocumentAsync()
    {
        return this._pickers.PickDocumentAsync();
    }

    /// <inheritdoc/>
    public Task<ExportTarget?> PickExportTargetAsync(string suggestedName, string? folder)
    {
        return this._pickers.PickExportTargetAsync(suggestedName, folder);
    }

    /// <inheritdoc/>
    public Task<DocumentPath?> PickSaveTargetAsync(string suggestedName, string? folder)
    {
        return this._pickers.PickSaveTargetAsync(suggestedName, folder);
    }

    /// <inheritdoc/>
    public Task<DocumentPath?> PickPdfTargetAsync(string suggestedName, string? folder)
    {
        return this._pickers.PickPdfTargetAsync(suggestedName, folder);
    }

    /// <inheritdoc/>
    public Task<DocumentPath?> PickDiagramTargetAsync(string suggestedName, string? folder, DiagramFormat format)
    {
        return this._pickers.PickDiagramTargetAsync(suggestedName, folder, format);
    }

    /// <inheritdoc/>
    public Task<DocumentPath?> PickImageAsync(string? folder)
    {
        return this._pickers.PickImageAsync(folder);
    }

    /// <inheritdoc/>
    public async Task<SaveChoice> AskSaveChangesAsync(string name)
    {
        SaveChangesWindow dialog = new SaveChangesWindow(name);
        return await dialog.ShowDialog<SaveChoice>(this).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task<bool> ConfirmOpenAsync(string target)
    {
        ConfirmLinkWindow dialog = new ConfirmLinkWindow(target);
        return await dialog.ShowDialog<bool>(this).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task<SettingsChoice> ShowSettingsAsync(SettingsViewModel editor)
    {
        SettingsWindow dialog = new SettingsWindow { DataContext = editor };
        return await dialog.ShowDialog<SettingsChoice>(this).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task<bool> LaunchAsync(Uri address)
    {
        return await this.Launcher.LaunchUriAsync(address).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task<bool> LaunchAsync(FilePath path)
    {
        return await this.Launcher.LaunchFileInfoAsync(new FileInfo(path.Value)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task<bool> OpenFolderAsync(string folder)
    {
        DirectoryInfo info = new DirectoryInfo(folder);
        return info.Exists && await this.Launcher.LaunchDirectoryInfoAsync(info).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task CopyTextAsync(string text)
    {
        if (this.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(text).ConfigureAwait(true);
        }
    }

    /// <inheritdoc/>
    public async Task CopyRichTextAsync(string html, string text)
    {
        if (this.Clipboard is { } clipboard)
        {
            DataTransferItem item = DataTransferItem.CreateText(text);
            item.Set(ClipboardHtml.Format, ClipboardHtml.Bytes(html));
            DataTransfer transfer = new DataTransfer();
            transfer.Add(item);
            await clipboard.SetDataAsync(transfer).ConfigureAwait(true);
        }
    }

    /// <inheritdoc/>
    public void Quit()
    {
        this.QuitRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Closes the window without asking anything, once Markpad has quit or the window holds no tab.
    /// </summary>
    public void CloseNow()
    {
        if (this.PlatformImpl is null)
        {
            return;
        }

        this._quit = Task.FromResult(true);
        this.Close();
    }

    #endregion Public Methods

    #region Protected Methods

    /// <inheritdoc/>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnClosing(e);
        if (this.HasQuit() || this.DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        e.Cancel = true;
        if (this._quit is null)
        {
            this._quit = this.CloseHandler is { } close ? close(e.CloseReason) : viewModel.QuitAsync();
            _ = this.CloseAfterQuitAsync(this._quit);
        }
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != WindowStateProperty)
        {
            return;
        }

        this.ShowMaximizeOrRestore();
    }

    #endregion Protected Methods

    #region Private Methods

    /// <summary>
    /// Gets whether the view model's quit has completed, so the window can close: it kept the tabs, or the user
    /// answered for every unsaved one. A quit that failed lets the window close too, rather than trap the user.
    /// </summary>
    /// <returns><see langword="true"/> when the window can close.</returns>
    private bool HasQuit()
    {
        Task<bool>? quit = this._quit;
        if (quit is null || !quit.IsCompleted)
        {
            return false;
        }

        return !quit.IsCompletedSuccessfully || quit.Result;
    }

    /// <summary>
    /// Waits for the view model's quit, then closes the window for good (PRD SAVE-4), or keeps it open when the user
    /// cancelled closing an unsaved tab (PRD SESS-4).
    /// </summary>
    /// <param name="quit">The view model's quit.</param>
    /// <returns>A task that completes when the window is closing or stays open.</returns>
    private async Task CloseAfterQuitAsync(Task<bool> quit)
    {
        try
        {
            await quit.ConfigureAwait(true);
        }
        finally
        {
            if (this.HasQuit())
            {
                Dispatcher.UIThread.Post(() => this.Close());
            }
            else
            {
                this._quit = null;
            }
        }
    }

    /// <summary>
    /// Shrinks the window's starting size to fit the screen it opens on. The size in the markup suits a large
    /// screen; on a small or highly scaled one it would put the title bar and the bottom edge off screen.
    /// </summary>
    private void FitToScreen()
    {
        Screen? screen = this.Screens.ScreenFromWindow(this) ?? this.Screens.Primary;
        if (screen is null)
        {
            return;
        }

        PixelRect workingArea = screen.WorkingArea;
        this.Width = Math.Min(this.Width, workingArea.Width / screen.Scaling * ScreenShare);
        this.Height = Math.Min(this.Height, workingArea.Height / screen.Scaling * ScreenShare);
    }

    /// <summary>
    /// Passes Ctrl going down or up to the page, which sees keys only while it has the keyboard, so pressing Ctrl with
    /// the pointer still over a link shows its preview.
    /// </summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The key event.</param>
    private void OnCtrlKey(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftCtrl or Key.RightCtrl)
        {
            this.Page.PressCtrl(e.RoutedEvent == KeyDownEvent);
        }
    }

    /// <summary>
    /// Shows the page again in place of the folder list when a tab is clicked, the selected one included, and moves
    /// the keyboard focus into it, so typing goes to the document rather than the tab strip. Selecting another tab
    /// would show the page anyway; the selected one's click changes nothing else, so it is caught here, even after the
    /// tab strip has handled it. The focus stays put after a right click, which opens the tab's menu, and after a
    /// click on its close button.
    /// </summary>
    /// <param name="sender">The tab strip.</param>
    /// <param name="e">The release.</param>
    private void OnTabReleased(object? sender, PointerReleasedEventArgs e)
    {
        (this.DataContext as MainWindowViewModel)?.Folder.Close();
        bool onButton = (e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true) is not null;
        if (e.InitialPressMouseButton == MouseButton.Left && !onButton)
        {
            this.Page.FocusPage();
        }
    }

    /// <summary>
    /// Hides the outline, or shows it again at the width it had, when the side pane button is clicked.
    /// </summary>
    /// <param name="sender">The side pane button.</param>
    /// <param name="e">The click.</param>
    private void OnSidePaneClick(object? sender, RoutedEventArgs e)
    {
        if (this.OutlineList.IsVisible)
        {
            this._outlineWidth = new GridLength(this.OutlineLayout.Width.Pixels);
        }

        this.ShowOutline(!this.OutlineList.IsVisible);
        this.OutlineLayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Shows the outline at the width it last had, or hides it.
    /// </summary>
    /// <param name="shown">Whether to show it.</param>
    private void ShowOutline(bool shown)
    {
        this.ContentGrid.ColumnDefinitions[OutlineColumn].Width = shown ? this._outlineWidth : new GridLength(0);
        this.OutlineList.IsVisible = shown;
        this.OutlineSplitter.IsVisible = shown;
        string tip = shown ? "Hide the outline" : "Show the outline";
        ToolTip.SetTip(this.SidePaneButton, tip);
        AutomationProperties.SetName(this.SidePaneButton, tip);
    }

    /// <summary>
    /// Minimizes the window when its minimize button is clicked.
    /// </summary>
    /// <param name="sender">The minimize button.</param>
    /// <param name="e">The click.</param>
    private void OnMinimizeClick(object? sender, RoutedEventArgs e)
    {
        this.WindowState = WindowState.Minimized;
    }

    /// <summary>
    /// Maximizes the window when its maximize button is clicked, or restores it when it is already maximized.
    /// </summary>
    /// <param name="sender">The maximize button.</param>
    /// <param name="e">The click.</param>
    private void OnMaximizeClick(object? sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    /// <summary>
    /// Closes the window, and with it the app, when its close button is clicked.
    /// </summary>
    /// <param name="sender">The close button.</param>
    /// <param name="e">The click.</param>
    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        this.Close();
    }

    /// <summary>
    /// Shows the maximize button as Restore while the window is maximized, as a standard title bar does.
    /// </summary>
    private void ShowMaximizeOrRestore()
    {
        bool maximized = this.WindowState == WindowState.Maximized;
        this.MaximizeIcon.Data = this.FindResource(maximized ? RestoreIconKey : MaximizeIconKey) as Geometry;
        AutomationProperties.SetName(this.MaximizeButton, maximized ? "Restore" : "Maximize");
    }

    #endregion Private Methods
}
