namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// How a tab shows its document (docs/SDD.md section 4.3, PRD OPEN-7, PLAIN-1).
/// </summary>
public enum TabMode
{
    /// <summary>
    /// The editor, with Markdown syntax shown only on the line being edited.
    /// </summary>
    LivePreview,

    /// <summary>
    /// The editor, with Markdown syntax colored and always shown.
    /// </summary>
    Source,

    /// <summary>
    /// The rendered document, full width.
    /// </summary>
    Read,

    /// <summary>
    /// The editor, with no Markdown features.
    /// </summary>
    PlainText,

    /// <summary>
    /// The editor, with YAML syntax colored and no Markdown features (PRD PLAIN-6).
    /// </summary>
    Yaml,

    /// <summary>
    /// The editor, with TOML syntax colored and no Markdown features (PRD PLAIN-6).
    /// </summary>
    Toml,
}
