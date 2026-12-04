namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// A document's front matter, read and drawn: the properties, and the HTML that shows them above the body.
/// </summary>
internal sealed record PropertiesSection
{
    /// <summary>
    /// Gets the top-level properties, in document order.
    /// </summary>
    required public DocumentProperty[] Properties { get; init; }

    /// <summary>
    /// Gets the HTML for the properties table, not yet sanitized. Empty when the document has no front matter.
    /// </summary>
    required public HtmlFragment Html { get; init; }
}
