namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The Markdown written from pasted HTML, and whether it is a run of text or blocks: a run of text goes in at the
/// cursor as it is, and blocks go on lines of their own, apart from the text around them (docs/SDD.md section 4.5).
/// </summary>
public sealed record PastedMarkdown
{
    /// <summary>
    /// Gets the Markdown, with every line ending as a line feed and no blank line before or after it.
    /// </summary>
    required public MarkdownSource Markdown { get; init; }

    /// <summary>
    /// Gets a value indicating whether the Markdown is one paragraph, which reads the same wherever it goes in a
    /// line. Anything else, such as a heading, a list or two paragraphs, needs lines of its own.
    /// </summary>
    required public bool IsInline { get; init; }
}
