namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// One heading in a document's outline.
/// </summary>
public sealed record OutlineHeading
{
    /// <summary>
    /// Gets the heading's level.
    /// </summary>
    required public HeadingLevel Level { get; init; }

    /// <summary>
    /// Gets the heading's text, without Markdown syntax.
    /// </summary>
    required public HeadingText Text { get; init; }

    /// <summary>
    /// Gets the identifier the rendered heading carries, the target of <c>#</c> links.
    /// </summary>
    required public HeadingAnchor Anchor { get; init; }

    /// <summary>
    /// Gets where the heading starts in the document's text.
    /// </summary>
    required public SourceOffset Position { get; init; }
}
