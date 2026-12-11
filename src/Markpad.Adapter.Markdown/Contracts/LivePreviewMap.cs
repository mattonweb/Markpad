namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// What Live Preview draws over one version of a document's text, for the part of it near the view (docs/SDD.md
/// section 4.4), with the facts the window shows beside it.
/// </summary>
public sealed record LivePreviewMap
{
    /// <summary>
    /// Gets whether the text could be mapped, or why it could not.
    /// </summary>
    required public RenderOutcome Outcome { get; init; }

    /// <summary>
    /// Gets the stretch of text the map covers: the visible range and two screens either side. Every block that
    /// overlaps it is mapped whole.
    /// </summary>
    required public SourceRange Covered { get; init; }

    /// <summary>
    /// Gets the entries, in document order. An entry may sit inside another, as a bold word sits inside a heading.
    /// </summary>
    required public LivePreviewEntry[] Entries { get; init; }

    /// <summary>
    /// Gets the whole document's headings, for the outline panel.
    /// </summary>
    required public OutlineHeading[] Outline { get; init; }

    /// <summary>
    /// Gets the blocks an identifier names, written <c>^id</c>, in document order, so a link to one can be followed.
    /// </summary>
    public AnchoredBlock[] Blocks { get; init; } = [];

    /// <summary>
    /// Gets each distinct link address the mapped text holds, resolved, so a Ctrl+click can be followed.
    /// </summary>
    required public DocumentLink[] Links { get; init; }

    /// <summary>
    /// Gets every image the widgets show.
    /// </summary>
    required public ImageResource[] Images { get; init; }
}
