namespace Markpad.Application.Desktop.Views;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Export.Contracts;

/// <summary>
/// The window's file dialogs: Open, Save As, the exports, Insert image, and saving a diagram. The window answers its
/// view model's requests for them through these.
/// </summary>
internal sealed class FilePickers
{
    /// <summary>
    /// The files the Open dialog offers first.
    /// </summary>
    private static readonly FilePickerFileType MarkdownFiles = new FilePickerFileType("Markdown")
    {
        Patterns = ["*.md", "*.markdown", "*.mdown", "*.mkd"],
    };

    /// <summary>
    /// The YAML files Open and Save As offer (PRD PLAIN-6).
    /// </summary>
    private static readonly FilePickerFileType YamlFiles = new FilePickerFileType("YAML")
    {
        Patterns = ["*.yml", "*.yaml"],
    };

    /// <summary>
    /// The TOML files Open and Save As offer (PRD PLAIN-6).
    /// </summary>
    private static readonly FilePickerFileType TomlFiles = new FilePickerFileType("TOML")
    {
        Patterns = ["*.toml"],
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
    /// The file type a diagram saves as PNG (PRD NAV-5).
    /// </summary>
    private static readonly FilePickerFileType PngImage = new FilePickerFileType("PNG image")
    {
        Patterns = ["*.png"],
    };

    /// <summary>
    /// The file type a diagram saves as SVG (PRD NAV-5).
    /// </summary>
    private static readonly FilePickerFileType SvgImage = new FilePickerFileType("SVG image")
    {
        Patterns = ["*.svg"],
    };

    /// <summary>
    /// The window, which shows Avalonia's dialogs and owns Windows' own.
    /// </summary>
    private readonly TopLevel _window;

    /// <summary>
    /// Windows' Open and Save dialogs, which show hidden folders; <see langword="null"/> on Linux, where Avalonia's are
    /// shown.
    /// </summary>
    private WindowsDialogs? _dialogs;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FilePickers"/> class.
    /// </summary>
    /// <param name="window">The window, which shows Avalonia's dialogs and owns Windows' own.</param>
    public FilePickers(TopLevel window)
    {
        ArgumentNullException.ThrowIfNull(window);
        this._window = window;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Shows Windows' Open and Save dialogs from now on in place of Avalonia's, so hidden folders show (PRD OPEN-12).
    /// </summary>
    /// <param name="dialogs">The dialogs.</param>
    public void UseWindowsDialogs(WindowsDialogs dialogs)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        this._dialogs = dialogs;
    }

    /// <inheritdoc cref="IWindowServices.PickDocumentAsync"/>
    public async Task<DocumentLocation?> PickDocumentAsync()
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Open",
            AllowMultiple = false,
            FileTypeFilter = [MarkdownFiles, YamlFiles, TomlFiles, FilePickerFileTypes.All],
        };
        string? path = await this.PickFileAsync(options, folder: null).ConfigureAwait(true);
        return path is null ? null : new DocumentLocation(path);
    }

    /// <inheritdoc cref="IWindowServices.PickExportTargetAsync"/>
    public async Task<ExportTarget?> PickExportTargetAsync(string suggestedName, string? folder)
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Export as HTML",
            SuggestedFileName = suggestedName,
            DefaultExtension = "html",
            FileTypeChoices = [SingleFilePage, FolderPage],
            ShowOverwritePrompt = true,
        };
        (string? path, FilePickerFileType? type) = await this.PickTargetAsync(options, folder).ConfigureAwait(true);
        ExportForm form = type?.Name == FolderPage.Name ? ExportForm.FileAndFolder : ExportForm.SingleFile;
        return path is null ? null : new ExportTarget { Path = new DocumentPath(path), Form = form };
    }

    /// <inheritdoc cref="IWindowServices.PickSaveTargetAsync"/>
    public async Task<DocumentPath?> PickSaveTargetAsync(string suggestedName, string? folder)
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Save As",
            SuggestedFileName = suggestedName,
            DefaultExtension = "md",
            FileTypeChoices =
                [MarkdownFiles, FilePickerFileTypes.TextPlain, YamlFiles, TomlFiles, FilePickerFileTypes.All],
            ShowOverwritePrompt = true,
        };
        (string? path, _) = await this.PickTargetAsync(options, folder).ConfigureAwait(true);
        return path is null ? null : new DocumentPath(path);
    }

    /// <inheritdoc cref="IWindowServices.PickPdfTargetAsync"/>
    public async Task<DocumentPath?> PickPdfTargetAsync(string suggestedName, string? folder)
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Export as PDF",
            SuggestedFileName = suggestedName,
            DefaultExtension = "pdf",
            FileTypeChoices = [FilePickerFileTypes.Pdf],
            ShowOverwritePrompt = true,
        };
        (string? path, _) = await this.PickTargetAsync(options, folder).ConfigureAwait(true);
        return path is null ? null : new DocumentPath(path);
    }

    /// <inheritdoc cref="IWindowServices.PickImageAsync"/>
    public async Task<DocumentPath?> PickImageAsync(string? folder)
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Insert image",
            AllowMultiple = false,
            FileTypeFilter = [ImageFiles],
        };
        string? path = await this.PickFileAsync(options, folder).ConfigureAwait(true);
        return path is not null && Path.IsPathFullyQualified(path) ? new DocumentPath(path) : null;
    }

    /// <inheritdoc cref="IWindowServices.PickDiagramTargetAsync"/>
    public async Task<DocumentPath?> PickDiagramTargetAsync(string suggestedName, string? folder, DiagramFormat format)
    {
        bool png = format == DiagramFormat.Png;
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = png ? "Save diagram as PNG" : "Save diagram as SVG",
            SuggestedFileName = suggestedName,
            DefaultExtension = png ? "png" : "svg",
            FileTypeChoices = [png ? PngImage : SvgImage],
            ShowOverwritePrompt = true,
        };
        (string? path, _) = await this.PickTargetAsync(options, folder).ConfigureAwait(true);
        return path is null ? null : new DocumentPath(path);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Shows Windows' Open dialog, or Avalonia's when it cannot be shown or on Linux.
    /// </summary>
    /// <param name="options">What the dialog shows, but for the folder it opens in.</param>
    /// <param name="folder">The folder it opens in, or <see langword="null"/> for the one last used.</param>
    /// <returns>The path chosen, or <see langword="null"/> when the dialog was cancelled.</returns>
    private async Task<string?> PickFileAsync(FilePickerOpenOptions options, string? folder)
    {
        (bool shown, string? path) = this.PickFileInWindows(options, folder);
        if (shown)
        {
            return path;
        }

        IStorageProvider storage = this._window.StorageProvider;
        options.SuggestedStartLocation = folder is null
            ? null
            : await storage.TryGetFolderFromPathAsync(folder).ConfigureAwait(true);
        IReadOnlyList<IStorageFile> files = await storage.OpenFilePickerAsync(options).ConfigureAwait(true);
        return files.Count == 0 ? null : files[0].TryGetLocalPath();
    }

    /// <summary>
    /// Shows Windows' Open dialog, on Windows, once the window has a handle to own it.
    /// </summary>
    /// <param name="options">What the dialog shows, but for the folder it opens in.</param>
    /// <param name="folder">The folder it opens in, or <see langword="null"/> for the one Windows remembers.</param>
    /// <returns>Whether it was shown, and the path chosen.</returns>
    private (bool Shown, string? Path) PickFileInWindows(FilePickerOpenOptions options, string? folder)
    {
        return OperatingSystem.IsWindows() && this._dialogs is { } dialogs
            && this._window.TryGetPlatformHandle() is { } handle
            ? WindowsPickers.PickFile(dialogs.Open, new OwnerWindow(handle.Handle), options, folder)
            : (false, null);
    }

    /// <summary>
    /// Shows Windows' Save dialog, or Avalonia's when it cannot be shown or on Linux.
    /// </summary>
    /// <param name="options">What the dialog shows, but for the folder it opens in.</param>
    /// <param name="folder">The folder it opens in, or <see langword="null"/> for the one last used.</param>
    /// <returns>The path and type chosen; no path when the dialog was cancelled.</returns>
    private async Task<(string? Path, FilePickerFileType? Type)> PickTargetAsync(
        FilePickerSaveOptions options,
        string? folder)
    {
        (bool shown, string? path, FilePickerFileType? type) = this.PickTargetInWindows(options, folder);
        if (shown)
        {
            return (path, type);
        }

        IStorageProvider storage = this._window.StorageProvider;
        options.SuggestedStartLocation = folder is null
            ? null
            : await storage.TryGetFolderFromPathAsync(folder).ConfigureAwait(true);
        SaveFilePickerResult result = await storage.SaveFilePickerWithResultAsync(options).ConfigureAwait(true);
        return (result.File?.TryGetLocalPath(), result.SelectedFileType);
    }

    /// <summary>
    /// Shows Windows' Save dialog, on Windows, once the window has a handle to own it.
    /// </summary>
    /// <param name="options">What the dialog shows, but for the folder it opens in.</param>
    /// <param name="folder">The folder it opens in, or <see langword="null"/> for the one Windows remembers.</param>
    /// <returns>Whether it was shown, and the path and type chosen.</returns>
    private (bool Shown, string? Path, FilePickerFileType? Type) PickTargetInWindows(
        FilePickerSaveOptions options,
        string? folder)
    {
        return OperatingSystem.IsWindows() && this._dialogs is { } dialogs
            && this._window.TryGetPlatformHandle() is { } handle
            ? WindowsPickers.PickTarget(dialogs.Save, new OwnerWindow(handle.Handle), options, folder)
            : (false, null, null);
    }

    #endregion Private Methods
}
