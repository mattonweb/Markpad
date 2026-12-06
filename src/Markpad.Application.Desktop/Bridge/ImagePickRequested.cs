namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The user chose Image in the editor's right-click menu: the host asks for an image file, saves it in the attachment
/// folder and sends the link back to insert at the cursor, as the toolbar's Image button does (PRD IMG-9).
/// </summary>
internal sealed record ImagePickRequested : PageMessage
{
    /// <summary>
    /// Gets the tab.
    /// </summary>
    required public TabId Tab { get; init; }
}
