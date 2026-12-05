namespace Markpad.Application.Desktop.Bridge;

/// <summary>
/// How the page shows a tab. Live Preview arrives in milestone 6; until then a Live Preview tab shows as Source.
/// </summary>
internal enum PageMode
{
    /// <summary>
    /// The rendered view, read-only.
    /// </summary>
    Read,

    /// <summary>
    /// The editor, with Markdown coloring.
    /// </summary>
    Source,

    /// <summary>
    /// The editor, with no Markdown coloring (PRD PLAIN-1).
    /// </summary>
    PlainText,
}
