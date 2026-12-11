namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// A block that an Obsidian block identifier names, written <c>^id</c> at the end of its text, which a link such as
/// <c>[[Note#^id]]</c> reaches.
/// </summary>
public sealed record AnchoredBlock
{
    /// <summary>
    /// Gets the anchor a link names it by, with its caret: <c>^id</c>. It is the block's <c>id</c> in the HTML.
    /// </summary>
    required public HeadingAnchor Anchor { get; init; }

    /// <summary>
    /// Gets where the block starts in the source text: a list item's start for an identifier in a list item.
    /// </summary>
    required public SourceOffset Position { get; init; }
}
