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
    /// Whether documents save themselves.
    /// </summary>
    public const string Autosave = "autosave";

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
    /// Whether Source mode shows the rendered view beside it.
    /// </summary>
    public const string SourceSideView = "sourceSideView";

    /// <summary>
    /// The longest text Live Preview shows.
    /// </summary>
    public const string PreviewSizeThreshold = "previewSizeThreshold";

    /// <summary>
    /// Whether Markpad looks for a new version by itself.
    /// </summary>
    public const string CheckForUpdates = "checkForUpdates";

    /// <summary>
    /// Every setting's key, in the order the schema lists them.
    /// </summary>
    public static readonly string[] Settings =
    [
        OpenMode,
        NewTabMode,
        RestoreSession,
        Theme,
        AllowRemoteImages,
        AttachmentFolder,
        Autosave,
        EditorFontFamily,
        EditorFontSize,
        LineNumbers,
        WordWrap,
        SourceSideView,
        PreviewSizeThreshold,
        CheckForUpdates,
    ];

    /// <summary>
    /// Every key a settings file may hold: the settings and <see cref="Schema"/>.
    /// </summary>
    public static readonly FrozenSet<string> Known = [.. Settings, Schema];
}
