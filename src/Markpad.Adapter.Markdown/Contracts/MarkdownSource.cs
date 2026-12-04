namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// The Markdown text of one document version. Every line ends with a line feed, so an offset in this text is the
/// same number in Markdig's syntax tree and in the editor.
/// </summary>
public readonly record struct MarkdownSource
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MarkdownSource"/> class.
    /// </summary>
    /// <param name="value">The document's text.</param>
    public MarkdownSource(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the document's text.
    /// </summary>
    public string Value { get; }
}
