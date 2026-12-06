namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Turns pasted HTML into the Markdown that writes the same document: headings, emphasis, links, lists, quotes, code,
/// tables and images (docs/SDD.md section 4.5).
/// </summary>
public interface IHtmlConverter
{
    /// <summary>
    /// Writes pasted HTML as Markdown. Safe to call from several threads at once.
    /// </summary>
    /// <param name="html">The pasted HTML.</param>
    /// <returns>
    /// The Markdown, and whether it is one paragraph; or <see langword="null"/> when the HTML has no formatting
    /// Markdown can write, as when it was copied from a code editor, so the paste's plain text serves better.
    /// </returns>
    PastedMarkdown? ToMarkdown(PastedHtml html);
}
