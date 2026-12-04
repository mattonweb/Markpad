namespace Markpad.Application.Desktop.Views;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.ViewModels;

/// <summary>
/// The main window: a toolbar, the notice bar, the outline, and the document page. It provides the dialogs and the
/// hand-off to Windows that its view model asks for.
/// </summary>
internal sealed partial class MainWindow : Window, IWindowServices
{
    /// <summary>
    /// The files the Open dialog offers first.
    /// </summary>
    private static readonly FilePickerFileType MarkdownFiles = new FilePickerFileType("Markdown")
    {
        Patterns = ["*.md", "*.markdown"],
    };

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow()
    {
        this.InitializeComponent();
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
}
