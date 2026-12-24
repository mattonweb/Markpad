namespace Markpad.Adapter.Settings.Services;

using System.Collections.Frozen;

/// <summary>
/// The keys of <c>settings.json</c>, as the file and its schema spell them (docs/SDD.md section 7).
/// </summary>
internal static class SettingKeys
{
    /// <summary>
    /// The key that names the file's JSON schema, which is not a setting.
    /// </summary>
    public const string Schema = "$schema";

    /// <summary>
    /// The mode a Markdown file opens in.
    /// </summary>
    public const string OpenMode = "openMode";

    /// <summary>
    /// What a new tab holds.
    /// </summary>
    public const string NewTabMode = "newTabMode";

    /// <summary>
    /// The encoding a new file is saved in.
    /// </summary>
    public const string NewFileEncoding = "newFileEncoding";

    /// <summary>
    /// How the lines of a new file end.
    /// </summary>
    public const string NewFileLineEnding = "newFileLineEnding";

    /// <summary>
    /// Whether tabs are kept across restarts.
    /// </summary>
    public const string RestoreSession = "restoreSession";

    /// <summary>
    /// The theme.
    /// </summary>
    public const string Theme = "theme";

    /// <summary>
    /// Whether images on the web load.
    /// </summary>
    public const string AllowRemoteImages = "allowRemoteImages";

    /// <summary>
    /// The folder pasted images go in.
    /// </summary>
    public const string AttachmentFolder = "attachmentFolder";

    /// <summary>
    /// The editor's font family.
    /// </summary>
    public const string EditorFontFamily = "editorFontFamily";

    /// <summary>
    /// The editor's font size.
    /// </summary>
    public const string EditorFontSize = "editorFontSize";

    /// <summary>
    /// Whether the editor shows line numbers.
    /// </summary>
    public const string LineNumbers = "lineNumbers";

    /// <summary>
    /// Whether the editor wraps long lines.
    /// </summary>
    public const string WordWrap = "wordWrap";

    /// <summary>
    /// Whether the editor checks spelling.
    /// </summary>
    public const string CheckSpelling = "checkSpelling";

    /// <summary>
    /// The longest text Live Preview shows.
    /// </summary>
    public const string PreviewSizeThreshold = "previewSizeThreshold";

    /// <summary>
    /// Whether Markpad looks for a new version by itself.
    /// </summary>
    public const string CheckForUpdates = "checkForUpdates";

    /// <summary>
    /// The paper a PDF export is laid out on.
    /// </summary>
    public const string PdfPaper = "pdfPaper";

    /// <summary>
    /// The margins around each page of a PDF export.
    /// </summary>
    public const string PdfMargins = "pdfMargins";

    /// <summary>
    /// The size of a custom paper for PDF export.
    /// </summary>
    public const string PdfPaperSize = "pdfPaperSize";

    /// <summary>
    /// The margin on each side of a PDF's pages, when the margins are custom.
    /// </summary>
    public const string PdfMarginSides = "pdfMarginSides";

    /// <summary>
    /// Every setting's key, in the order the schema lists them.
    /// </summary>
    public static readonly string[] Settings =
    [
        OpenMode,
        NewTabMode,
        NewFileEncoding,
        NewFileLineEnding,
        RestoreSession,
        Theme,
        AllowRemoteImages,
        AttachmentFolder,
        EditorFontFamily,
        EditorFontSize,
        LineNumbers,
        WordWrap,
        CheckSpelling,
        PreviewSizeThreshold,
        CheckForUpdates,
        PdfPaper,
        PdfMargins,
        PdfPaperSize,
        PdfMarginSides,
    ];

    /// <summary>
    /// Every key a settings file may hold: the settings and <see cref="Schema"/>.
    /// </summary>
    public static readonly FrozenSet<string> Known = [.. Settings, Schema];
}
