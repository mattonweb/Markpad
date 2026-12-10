namespace Markpad.Application.Desktop.Bridge;

/// <summary>
/// The page made a rich-text copy, for the host to write to the clipboard as HTML and text (PRD EXP-5): of a selection
/// in Read mode, or of the whole document, as the answer to a <c>copyRichText</c> message.
/// </summary>
internal sealed record RichTextCopied : PageMessage
{
    /// <summary>
    /// Gets the copy's HTML, with its styles written into each element. It is empty when the page could not make the
    /// copy.
    /// </summary>
    required public string Html { get; init; }

    /// <summary>
    /// Gets the copy's text, for programs that take only text.
    /// </summary>
    required public string Text { get; init; }

    /// <summary>
    /// Gets a value indicating whether the copy is of the whole document, which the notice bar says was copied.
    /// </summary>
    required public bool IsDocument { get; init; }
}
