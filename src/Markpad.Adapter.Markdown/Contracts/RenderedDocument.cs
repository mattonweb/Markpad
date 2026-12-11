namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// One rendered version of a document: its sanitized HTML body and the facts the window shows beside it.
/// </summary>
public sealed record RenderedDocument
{
    /// <summary>
    /// Gets whether the document rendered, or why it did not.
    /// </summary>
    required public RenderOutcome Outcome { get; init; }

    /// <summary>
    /// Gets the sanitized HTML body. The front matter properties table comes first when the document has front
    /// matter. Every top-level block carries a <c>data-source-from</c> attribute holding its <see cref="SourceOffset"/>.
    /// </summary>
    required public HtmlFragment Body { get; init; }

    /// <summary>
    /// Gets the document's headings, in document order, for the outline panel.
    /// </summary>
    required public OutlineHeading[] Outline { get; init; }

    /// <summary>
    /// Gets the blocks an identifier names, written <c>^id</c>, in document order, so a link to one can be followed.
    /// </summary>
    public AnchoredBlock[] Blocks { get; init; } = [];

    /// <summary>
    /// Gets the top-level front matter properties, in document order. Empty when there is no front matter or it is
    /// not a YAML mapping.
    /// </summary>
    required public DocumentProperty[] Properties { get; init; }

    /// <summary>
    /// Gets each distinct link address in the body, resolved, in document order.
    /// </summary>
    required public DocumentLink[] Links { get; init; }

    /// <summary>
    /// Gets every image the body references, in document order, with what became of each.
    /// </summary>
    required public ImageResource[] Images { get; init; }
}
