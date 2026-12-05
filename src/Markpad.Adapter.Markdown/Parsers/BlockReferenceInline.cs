namespace Markpad.Adapter.Markdown.Parsers;

using Markdig.Syntax.Inlines;

/// <summary>
/// A block's identifier, written <c>^block-id</c> at the end of the block. The marker is hidden and the block takes
/// the identifier as its <c>id</c>, so <c>[[Note#^block-id]]</c> can reach it (PRD OBS-9).
/// </summary>
internal sealed class BlockReferenceInline : LeafInline
{
}
