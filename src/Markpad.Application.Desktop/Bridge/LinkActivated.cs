namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The user clicked a link that is not an anchor in the document, or any link in a linked note's preview.
/// </summary>
internal sealed record LinkActivated : PageMessage
{
    /// <summary>
    /// Gets the tab the link is in.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the link's address, as the rendered HTML holds it.
    /// </summary>
    required public LinkAddress Address { get; init; }

    /// <summary>
    /// Gets the request the preview the link is in answered, or <see langword="null"/> for a link in the document
    /// itself (docs/SDD.md section 12.23). A link in a preview leads from the linked note, not from the shown one.
    /// </summary>
    public PreviewRequest? Preview { get; init; }
}
