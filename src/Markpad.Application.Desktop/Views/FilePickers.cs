namespace Markpad.Application.Desktop.Views;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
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
    /// The window's storage, which shows the dialogs.
    /// </summary>
    private readonly IStorageProvider _storage;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FilePickers"/> class.
    /// </summary>
    /// <param name="storage">The window's storage, which shows the dialogs.</param>
    public FilePickers(IStorageProvider storage)
    {
        ArgumentNullException.ThrowIfNull(storage);
        this._storage = storage;
    }

    #endregion Constructors

    #region Public Methods

    /// <inheritdoc cref="IWindowServices.PickDocumentAsync"/>
    public async Task<DocumentLocation?> PickDocumentAsync()
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Open",
            AllowMultiple = false,
            FileTypeFilter = [MarkdownFiles, FilePickerFileTypes.All],
        };
        IReadOnlyList<IStorageFile> files = await this._storage
            .OpenFilePickerAsync(options)
            .ConfigureAwait(true);
        string? path = files.Count == 0 ? null : files[0].TryGetLocalPath();
        return path is null ? null : new DocumentLocation(path);
    }

    /// <inheritdoc cref="IWindowServices.PickExportTargetAsync"/>
    public async Task<ExportTarget?> PickExportTargetAsync(string suggestedName, string? folder)
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Export as HTML",
            SuggestedFileName = suggestedName,
            SuggestedStartLocation = folder is null
                ? null
                : await this._storage.TryGetFolderFromPathAsync(folder).ConfigureAwait(true),
            DefaultExtension = "html",
            FileTypeChoices = [SingleFilePage, FolderPage],
            ShowOverwritePrompt = true,
        };
        SaveFilePickerResult result = await this._storage
            .SaveFilePickerWithResultAsync(options)
            .ConfigureAwait(true);
        string? path = result.File?.TryGetLocalPath();
        ExportForm form = result.SelectedFileType?.Name == FolderPage.Name
            ? ExportForm.FileAndFolder
            : ExportForm.SingleFile;
        return path is null ? null : new ExportTarget { Path = new DocumentPath(path), Form = form };
    }

    /// <inheritdoc cref="IWindowServices.PickSaveTargetAsync"/>
    public async Task<DocumentPath?> PickSaveTargetAsync(string suggestedName, string? folder)
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Save As",
            SuggestedFileName = suggestedName,
            SuggestedStartLocation = folder is null
                ? null
                : await this._storage.TryGetFolderFromPathAsync(folder).ConfigureAwait(true),
            DefaultExtension = "md",
            FileTypeChoices = [MarkdownFiles, FilePickerFileTypes.TextPlain, FilePickerFileTypes.All],
            ShowOverwritePrompt = true,
        };
        IStorageFile? file = await this._storage.SaveFilePickerAsync(options).ConfigureAwait(true);
        string? path = file?.TryGetLocalPath();
        return path is null ? null : new DocumentPath(path);
    }

    /// <inheritdoc cref="IWindowServices.PickPdfTargetAsync"/>
    public async Task<DocumentPath?> PickPdfTargetAsync(string suggestedName, string? folder)
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Export as PDF",
            SuggestedFileName = suggestedName,
            SuggestedStartLocation = folder is null
                ? null
                : await this._storage.TryGetFolderFromPathAsync(folder).ConfigureAwait(true),
            DefaultExtension = "pdf",
            FileTypeChoices = [FilePickerFileTypes.Pdf],
            ShowOverwritePrompt = true,
        };
        IStorageFile? file = await this._storage.SaveFilePickerAsync(options).ConfigureAwait(true);
        string? path = file?.TryGetLocalPath();
        return path is null ? null : new DocumentPath(path);
    }

    /// <inheritdoc cref="IWindowServices.PickImageAsync"/>
    public async Task<DocumentPath?> PickImageAsync(string? folder)
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Insert image",
            AllowMultiple = false,
            SuggestedStartLocation = folder is null
                ? null
                : await this._storage.TryGetFolderFromPathAsync(folder).ConfigureAwait(true),
            FileTypeFilter = [ImageFiles],
        };
        IReadOnlyList<IStorageFile> files = await this._storage
            .OpenFilePickerAsync(options)
            .ConfigureAwait(true);
        return files.Count > 0 && files[0].TryGetLocalPath() is { } path && Path.IsPathFullyQualified(path)
            ? new DocumentPath(path)
            : null;
    }

    /// <inheritdoc cref="IWindowServices.PickDiagramTargetAsync"/>
    public async Task<DocumentPath?> PickDiagramTargetAsync(string suggestedName, string? folder, DiagramFormat format)
    {
        bool png = format == DiagramFormat.Png;
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = png ? "Save diagram as PNG" : "Save diagram as SVG",
            SuggestedFileName = suggestedName,
            SuggestedStartLocation = folder is null
                ? null
                : await this._storage.TryGetFolderFromPathAsync(folder).ConfigureAwait(true),
            DefaultExtension = png ? "png" : "svg",
            FileTypeChoices = [png ? PngImage : SvgImage],
            ShowOverwritePrompt = true,
        };
        IStorageFile? file = await this._storage.SaveFilePickerAsync(options).ConfigureAwait(true);
        string? path = file?.TryGetLocalPath();
        return path is null ? null : new DocumentPath(path);
    }

    #endregion Public Methods
}
