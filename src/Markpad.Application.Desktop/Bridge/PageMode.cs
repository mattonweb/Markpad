namespace Markpad.Application.Desktop.Bridge;

/// <summary>
/// How the page shows a tab.
/// </summary>
internal enum PageMode
{
    /// <summary>
    /// The rendered view, read-only.
    /// </summary>
    Read,

    /// <summary>
    /// The editor, with the syntax hidden and the blocks drawn away from the cursor (PRD LIVE-1).
    /// </summary>
    LivePreview,

    /// <summary>
    /// The editor, with Markdown coloring.
    /// </summary>
    Source,

    /// <summary>
    /// The editor, with no Markdown coloring (PRD PLAIN-1).
    /// </summary>
    PlainText,

    /// <summary>
    /// The editor, with YAML coloring (PRD PLAIN-6).
    /// </summary>
    Yaml,

    /// <summary>
    /// The editor, with TOML coloring (PRD PLAIN-6).
    /// </summary>
    Toml,
}
