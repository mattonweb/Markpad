namespace Markpad.Adapter.Markdown.Parsers;

using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// A wikilink, written <c>[[Note]]</c>, <c>[[Note|label]]</c> or <c>[[Note#Heading]]</c> (PRD OBS-1).
/// </summary>
internal sealed class WikiLinkInline : LeafInline
{
    /// <summary>
    /// Gets what the link names.
    /// </summary>
    required public WikiTarget Target { get; init; }

    /// <summary>
    /// Gets the source of the text the link shows: its label, or its target when it has none.
    /// </summary>
    required public SourceSpan TextSpan { get; init; }
}
