namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// The settings the user chose, from <c>settings.json</c> (docs/SDD.md section 7). Each one that the file leaves out,
/// or gives a value Markpad cannot use, has its default (PRD UI-3).
/// </summary>
public sealed record AppSettings
{
    /// <summary>
    /// The settings of a first run, with no settings file.
    /// </summary>
    public static readonly AppSettings Default = new AppSettings
    {
        OpenMode = OpenMode.LivePreview,
        NewTabMode = NewTabMode.Markdown,
        NewFileEncoding = NewFileEncoding.Utf8,
        NewFileLineEnding = NewFileLineEnding.CarriageReturnLineFeed,
        RestoreSession = true,
        Theme = ThemeChoice.System,
        AllowRemoteImages = true,
        AttachmentFolder = AttachmentFolderName.Default,
        EditorFontFamily = EditorFontFamily.Default,
        EditorFontSize = EditorFontSize.Default,
        LineNumbers = true,
        WordWrap = true,
        CheckSpelling = true,
        PreviewSizeThreshold = PreviewSizeThreshold.Default,
        CheckForUpdates = true,
        PdfPaper = PdfPaper.Automatic,
        PdfMargins = PdfMargins.Normal,
        PdfPaperSize = PdfPaperSize.Default,
        PdfMarginSides = PdfMarginSides.Default,
    };

    /// <summary>
    /// Gets the mode a Markdown file opens in (PRD OPEN-7).
    /// </summary>
    required public OpenMode OpenMode { get; init; }

    /// <summary>
    /// Gets what a new untitled tab holds (PRD TAB-2).
    /// </summary>
    required public NewTabMode NewTabMode { get; init; }

    /// <summary>
    /// Gets the encoding a new file is saved in (PRD EDIT-17).
    /// </summary>
    required public NewFileEncoding NewFileEncoding { get; init; }

    /// <summary>
    /// Gets how the lines of a new file end (PRD EDIT-17).
    /// </summary>
    required public NewFileLineEnding NewFileLineEnding { get; init; }

    /// <summary>
    /// Gets a value indicating whether tabs and unsaved text are kept across restarts (PRD SESS-8).
    /// </summary>
    required public bool RestoreSession { get; init; }

    /// <summary>
    /// Gets the theme (PRD UI-1).
    /// </summary>
    required public ThemeChoice Theme { get; init; }

    /// <summary>
    /// Gets a value indicating whether images on the web load (PRD GFM-11).
    /// </summary>
    required public bool AllowRemoteImages { get; init; }

    /// <summary>
    /// Gets the folder pasted and dropped images go in outside a vault (PRD IMG-9).
    /// </summary>
    required public AttachmentFolderName AttachmentFolder { get; init; }

    /// <summary>
    /// Gets the editor's font family in Source and plain-text modes (PRD UI-4).
    /// </summary>
    required public EditorFontFamily EditorFontFamily { get; init; }

    /// <summary>
    /// Gets the editor's font size in Source and plain-text modes (PRD UI-4).
    /// </summary>
    required public EditorFontSize EditorFontSize { get; init; }

    /// <summary>
    /// Gets a value indicating whether Source and plain-text modes show line numbers (PRD EDIT-3).
    /// </summary>
    required public bool LineNumbers { get; init; }

    /// <summary>
    /// Gets a value indicating whether the editor wraps long lines (PRD EDIT-3).
    /// </summary>
    required public bool WordWrap { get; init; }

    /// <summary>
    /// Gets a value indicating whether Live Preview and Source modes underline misspelled words and the right-click
    /// menu suggests others (PRD EDIT-15).
    /// </summary>
    required public bool CheckSpelling { get; init; }

    /// <summary>
    /// Gets the longest text Live Preview shows (PRD QUAL-2).
    /// </summary>
    required public PreviewSizeThreshold PreviewSizeThreshold { get; init; }

    /// <summary>
    /// Gets a value indicating whether Markpad looks for a new version by itself, at startup and once a day (PRD
    /// UPD-1). The window menu's Check for updates works either way.
    /// </summary>
    required public bool CheckForUpdates { get; init; }

    /// <summary>
    /// Gets the paper a PDF export is laid out on (PRD EXP-4).
    /// </summary>
    required public PdfPaper PdfPaper { get; init; }

    /// <summary>
    /// Gets the margins around each page of a PDF export (PRD EXP-4).
    /// </summary>
    required public PdfMargins PdfMargins { get; init; }

    /// <summary>
    /// Gets the size of a custom paper, which a <see cref="PdfPaper"/> of <see cref="PdfPaper.Custom"/> uses.
    /// </summary>
    required public PdfPaperSize PdfPaperSize { get; init; }

    /// <summary>
    /// Gets the margin on each side, which <see cref="PdfMargins"/> of <see cref="PdfMargins.Custom"/> uses.
    /// </summary>
    required public PdfMarginSides PdfMarginSides { get; init; }
}
