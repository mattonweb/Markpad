namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The pointer rests on a link: the page asks for a preview of the note it leads to (docs/SDD.md section 12.23).
/// </summary>
internal sealed record LinkPreviewRequested : PageMessage
{
    /// <summary>
    /// Gets the tab the link is in.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the link's address, as the page holds it.
    /// </summary>
    required public LinkAddress Address { get; init; }

    /// <summary>
    /// Gets the request's number, which the answer carries.
    /// </summary>
    required public PreviewRequest Request { get; init; }
}
