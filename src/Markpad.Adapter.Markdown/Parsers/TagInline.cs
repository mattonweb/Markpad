namespace Markpad.Adapter.Markdown.Parsers;

using Markdig.Syntax.Inlines;

/// <summary>
/// A tag, written <c>#tag</c> or <c>#nested/tag</c> (PRD OBS-8).
/// </summary>
internal sealed class TagInline : LeafInline
{
    /// <summary>
    /// Gets the tag as written, with its <c>#</c>.
    /// </summary>
    required public string Text { get; init; }
}
