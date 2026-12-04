namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// Sanitized HTML with no <c>&lt;html&gt;</c> or <c>&lt;head&gt;</c>, safe to place inside the document page.
/// </summary>
public readonly record struct HtmlFragment
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HtmlFragment"/> class.
    /// </summary>
    /// <param name="value">The HTML.</param>
    public HtmlFragment(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the HTML.
    /// </summary>
    public string Value { get; }
}
