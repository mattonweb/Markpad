namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The user pasted formatted text into a tab: the host writes its HTML as Markdown, or takes its plain text when the
/// HTML holds no formatting, and sends it back to insert at the cursor (docs/SDD.md section 4.5).
/// </summary>
internal sealed record HtmlPasted : PageMessage
{
    /// <summary>
    /// Gets the tab.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the paste's HTML.
    /// </summary>
    required public PastedHtml Html { get; init; }

    /// <summary>
    /// Gets the paste's plain text, which may be empty.
    /// </summary>
    required public string Text { get; init; }
}
