namespace Markpad.Adapter.Markdown.Parsers;

using Markdig.Syntax.Inlines;

/// <summary>
/// A comment inside a paragraph, written <c>%%text%%</c>, which is never rendered (PRD OBS-6).
/// </summary>
internal sealed class CommentInline : LeafInline
{
}
