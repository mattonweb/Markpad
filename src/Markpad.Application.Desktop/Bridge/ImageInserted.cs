namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The user pasted or dropped an image into a tab: the host saves it in the attachment folder and sends the link
/// back to insert at the cursor (PRD IMG-9, docs/SDD.md section 4.5).
/// </summary>
internal sealed record ImageInserted : PageMessage
{
    /// <summary>
    /// Gets the tab.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the dropped file's name, or <see langword="null"/> for a pasted image, which the page encoded as PNG.
    /// </summary>
    public string? FileName { get; init; }

    /// <summary>
    /// Gets the image's bytes.
    /// </summary>
    required public byte[] Content { get; init; }
}
