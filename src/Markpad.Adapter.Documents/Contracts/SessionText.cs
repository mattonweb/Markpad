namespace Markpad.Adapter.Documents.Contracts;

using System;

/// <summary>
/// A document's text as Markpad holds it while open: every line break is <c>\n</c> alone, so editor positions and
/// Markdig spans count the same characters (docs/SDD.md section 4.1). The text may be empty.
/// </summary>
public readonly record struct SessionText
{
    /// <summary>
    /// The empty text of a new untitled tab.
    /// </summary>
    public static readonly SessionText Empty = new SessionText(string.Empty);

    /// <summary>
    /// Initializes a new instance of the <see cref="SessionText"/> class.
    /// </summary>
    /// <param name="value">The text, with no carriage returns.</param>
    public SessionText(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Contains('\r', StringComparison.Ordinal))
        {
            throw new ArgumentException("Session text joins lines with \\n alone.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the text.
    /// </summary>
    public string Value { get; }
}
