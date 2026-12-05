namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The user clicked a link that is not an anchor in the document.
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
}
