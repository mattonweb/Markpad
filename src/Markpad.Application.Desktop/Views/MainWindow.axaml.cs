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
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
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
    /// The files the Open dialog offers first.
    /// </summary>
    private static readonly FilePickerFileType MarkdownFiles = new FilePickerFileType("Markdown")
    {
        Patterns = ["*.md", "*.markdown"],
    };

    /// <summary>
    /// The files the Image button's dialog offers: the image types Markpad saves as attachments.
    /// </summary>
    private static readonly FilePickerFileType ImageFiles = new FilePickerFileType("Images")
    {
        Patterns = ["*.png", "*.jpg", "*.jpeg", "*.gif", "*.webp", "*.svg", "*.bmp", "*.avif"],
    };

    /// <summary>
    /// The Export dialog's first file type: one self-contained HTML file.
    /// </summary>
    private static readonly FilePickerFileType SingleFilePage = new FilePickerFileType("Web page, single file")
    {
        Patterns = ["*.html"],
    };

    /// <summary>
    /// The Export dialog's second file type: an HTML file with a folder of images and scripts beside it.
    /// </summary>
    private static readonly FilePickerFileType FolderPage = new FilePickerFileType("Web page, with a folder")
    {
        Patterns = ["*.html"],
    };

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
        TabDragging.Attach(this.Tabs);
        this.Tabs.AddHandler(PointerReleasedEvent, this.OnTabReleased, RoutingStrategies.Bubble, true);
        TabListMenu.Attach(this.TabListButton);
        TableSizePicker.Attach(this.TableButton);
        this.OutlineSplitter.DragCompleted += (_, _) => this.OutlineLayoutChanged?.Invoke(this, EventArgs.Empty);
        this.FitToScreen();
    }

    #endregion Constructors

    #region Events

    /// <summary>
    /// Occurs when the user shows or hides the outline, or finishes dragging its edge.
    /// </summary>
    public event EventHandler? OutlineLayoutChanged;

    #endregion Events

    #region Properties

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

    /// <inheritdoc/>
    public async Task<DocumentLocation?> PickDocumentAsync()
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Open",
            AllowMultiple = false,
            FileTypeFilter = [MarkdownFiles, FilePickerFileTypes.All],
        };
        IReadOnlyList<IStorageFile> files = await this.StorageProvider
            .OpenFilePickerAsync(options)
            .ConfigureAwait(true);
        string? path = files.Count == 0 ? null : files[0].TryGetLocalPath();
        return path is null ? null : new DocumentLocation(path);
    }

    /// <inheritdoc/>
    public async Task<ExportTarget?> PickExportTargetAsync(string suggestedName, string? folder)
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Export as HTML",
            SuggestedFileName = suggestedName,
            SuggestedStartLocation = folder is null
                ? null
                : await this.StorageProvider.TryGetFolderFromPathAsync(folder).ConfigureAwait(true),
            DefaultExtension = "html",
            FileTypeChoices = [SingleFilePage, FolderPage],
            ShowOverwritePrompt = true,
        };
        SaveFilePickerResult result = await this.StorageProvider
            .SaveFilePickerWithResultAsync(options)
            .ConfigureAwait(true);
        string? path = result.File?.TryGetLocalPath();
        ExportForm form = result.SelectedFileType?.Name == FolderPage.Name
            ? ExportForm.FileAndFolder
            : ExportForm.SingleFile;
        return path is null ? null : new ExportTarget { Path = new DocumentPath(path), Form = form };
    }

    /// <inheritdoc/>
    public async Task<DocumentPath?> PickSaveTargetAsync(string suggestedName, string? folder)
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Save As",
            SuggestedFileName = suggestedName,
            SuggestedStartLocation = folder is null
                ? null
                : await this.StorageProvider.TryGetFolderFromPathAsync(folder).ConfigureAwait(true),
            DefaultExtension = "md",
            FileTypeChoices = [MarkdownFiles, FilePickerFileTypes.TextPlain, FilePickerFileTypes.All],
            ShowOverwritePrompt = true,
        };
        IStorageFile? file = await this.StorageProvider.SaveFilePickerAsync(options).ConfigureAwait(true);
        string? path = file?.TryGetLocalPath();
        return path is null ? null : new DocumentPath(path);
    }

    /// <inheritdoc/>
    public async Task<DocumentPath?> PickPdfTargetAsync(string suggestedName, string? folder)
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Export as PDF",
            SuggestedFileName = suggestedName,
            SuggestedStartLocation = folder is null
                ? null
                : await this.StorageProvider.TryGetFolderFromPathAsync(folder).ConfigureAwait(true),
            DefaultExtension = "pdf",
            FileTypeChoices = [FilePickerFileTypes.Pdf],
            ShowOverwritePrompt = true,
        };
        IStorageFile? file = await this.StorageProvider.SaveFilePickerAsync(options).ConfigureAwait(true);
        string? path = file?.TryGetLocalPath();
        return path is null ? null : new DocumentPath(path);
    }

    /// <inheritdoc/>
    public async Task<DocumentPath?> PickImageAsync(string? folder)
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Insert image",
            AllowMultiple = false,
            SuggestedStartLocation = folder is null
                ? null
                : await this.StorageProvider.TryGetFolderFromPathAsync(folder).ConfigureAwait(true),
            FileTypeFilter = [ImageFiles],
        };
        IReadOnlyList<IStorageFile> files = await this.StorageProvider
            .OpenFilePickerAsync(options)
            .ConfigureAwait(true);
        return files.Count > 0 && files[0].TryGetLocalPath() is { } path && Path.IsPathFullyQualified(path)
            ? new DocumentPath(path)
            : null;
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
            this._quit = viewModel.QuitAsync();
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
    /// Shows the page again in place of the folder list when a tab is clicked, the selected one included. Selecting
    /// another tab would show the page anyway; the selected one's click changes nothing else, so it is caught here,
    /// even after the tab strip has handled it.
    /// </summary>
    /// <param name="sender">The tab strip.</param>
    /// <param name="e">The release.</param>
    private void OnTabReleased(object? sender, PointerReleasedEventArgs e)
    {
        (this.DataContext as MainWindowViewModel)?.Folder.Close();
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
