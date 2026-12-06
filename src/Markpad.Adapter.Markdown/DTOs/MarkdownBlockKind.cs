namespace Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// What a block of Markdown written from pasted HTML is, as far as the blocks around it care.
/// </summary>
internal enum MarkdownBlockKind
{
    /// <summary>
    /// A paragraph, which reads the same in the middle of a line.
    /// </summary>
    Paragraph,

    /// <summary>
    /// A list, which follows a list item's text with no blank line.
    /// </summary>
    List,

    /// <summary>
    /// Any other block: a heading, a quote, a code block, a table or a rule.
    /// </summary>
    Other,
}
