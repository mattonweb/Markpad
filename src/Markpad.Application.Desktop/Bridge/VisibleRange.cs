namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The source offsets of the first and last blocks in view, after the view settles.
/// </summary>
internal sealed record VisibleRange : PageMessage
{
    /// <summary>
    /// Gets the tab in view.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the first block's source offset.
    /// </summary>
    required public SourceOffset From { get; init; }

    /// <summary>
    /// Gets the last block's source offset.
    /// </summary>
    required public SourceOffset To { get; init; }
}
