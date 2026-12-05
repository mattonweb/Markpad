namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Source text that Live Preview replaces with its rendered HTML, such as a table, an image, math or a diagram, until
/// the cursor or the selection reaches it (PRD LIVE-3). The HTML is the same Read mode shows, sanitized the same way.
/// </summary>
public sealed record LivePreviewWidget : LivePreviewEntry
{
    /// <summary>
    /// Gets the sanitized HTML. Math, diagrams and code are left for the render package to draw, as in Read mode.
    /// </summary>
    required public HtmlFragment Html { get; init; }

    /// <summary>
    /// Gets how the widget sits in the text.
    /// </summary>
    required public WidgetPlacement Placement { get; init; }

    /// <summary>
    /// Gets every image the widget shows, with what became of each.
    /// </summary>
    required public ImageResource[] Images { get; init; }
}
