namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// HTML the user pasted, as the clipboard holds it: from a web page, a word processor or Markpad's own Read mode.
/// It is never shown or trusted; it is only read for the Markdown it describes.
/// </summary>
public readonly record struct PastedHtml
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PastedHtml"/> class.
    /// </summary>
    /// <param name="value">The HTML.</param>
    public PastedHtml(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the HTML.
    /// </summary>
    public string Value { get; }
}
