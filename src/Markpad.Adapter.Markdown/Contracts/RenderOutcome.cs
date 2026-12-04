namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Whether a document rendered, or why it did not.
/// </summary>
public enum RenderOutcome
{
    /// <summary>
    /// The document rendered.
    /// </summary>
    Rendered,

    /// <summary>
    /// Markdig refused the text because its blocks or inlines nest deeper than Markdig allows, as in thousands of
    /// <c>&gt;</c> or <c>[</c> in a row. No ordinary document does this; the host shows the text in Source mode.
    /// </summary>
    NestedTooDeeply,
}
