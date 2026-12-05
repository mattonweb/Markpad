namespace Markpad.Application.Desktop.Views;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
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
    /// The maximize button's glyph in Segoe Fluent Icons and Segoe MDL2 Assets.
    /// </summary>
    private const string MaximizeSymbol = "\uE922";

    /// <summary>
    /// The glyph the maximize button shows while the window is maximized.
    /// </summary>
    private const string RestoreSymbol = "\uE923";

    /// <summary>
    /// The files the Open dialog offers first.
    /// </summary>
    private static readonly FilePickerFileType MarkdownFiles = new FilePickerFileType("Markdown")
    {
        Patterns = ["*.md", "*.markdown"],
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
    /// The view model's quit, which keeps every tab for the next start; <see langword="null"/> until the user closes
    /// the window. The window closes once it completes.
    /// </summary>
    private Task? _quit;

    /// <summary>
    /// The outline's width, as the splitter last left it, given back when the outline is shown again.
    /// </summary>
    private GridLength _outlineWidth = new GridLength(240);

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow()
    {
        this.InitializeComponent();
        TabDragging.Attach(this.Tabs);
        this.FitToScreen();
    }

    #endregion Constructors

    #region Public Methods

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
    public async Task<bool> LaunchAsync(Uri address)
    {
        return await this.Launcher.LaunchUriAsync(address).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task<bool> LaunchAsync(FilePath path)
    {
        return await this.Launcher.LaunchFileInfoAsync(new FileInfo(path.Value)).ConfigureAwait(true);
    }

    #endregion Public Methods

    #region Protected Methods

    /// <inheritdoc/>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnClosing(e);
        if (this._quit is { IsCompleted: true } || this.DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        e.Cancel = true;
        if (this._quit is null)
        {
            this._quit = this.QuitAsync(viewModel);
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
    /// Waits for the view model to keep every tab, then closes the window for good (PRD SAVE-4).
    /// </summary>
    /// <param name="viewModel">The window's view model.</param>
    /// <returns>A task that completes when the tabs are kept.</returns>
    private async Task QuitAsync(MainWindowViewModel viewModel)
    {
        try
        {
            await viewModel.QuitAsync().ConfigureAwait(true);
        }
        finally
        {
            Dispatcher.UIThread.Post(() => this.Close());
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
    /// Hides the outline, or shows it again at the width it had, when the side pane button is clicked.
    /// </summary>
    /// <param name="sender">The side pane button.</param>
    /// <param name="e">The click.</param>
    private void OnSidePaneClick(object? sender, RoutedEventArgs e)
    {
        ColumnDefinition pane = this.ContentGrid.ColumnDefinitions[0];
        bool hiding = this.OutlineList.IsVisible;
        if (hiding)
        {
            this._outlineWidth = pane.Width;
        }

        pane.Width = hiding ? new GridLength(0) : this._outlineWidth;
        this.OutlineList.IsVisible = !hiding;
        this.OutlineSplitter.IsVisible = !hiding;
        string tip = hiding ? "Show the outline" : "Hide the outline";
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
        this.MaximizeGlyph.Text = maximized ? RestoreSymbol : MaximizeSymbol;
        AutomationProperties.SetName(this.MaximizeButton, maximized ? "Restore" : "Maximize");
    }

    #endregion Private Methods
}
