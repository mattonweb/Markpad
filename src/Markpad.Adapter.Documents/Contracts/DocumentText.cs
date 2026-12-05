namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// A document's text together with the ending of each of its line breaks, which change together as the text is
/// edited.
/// </summary>
public sealed record DocumentText
{
    /// <summary>
    /// Gets the text, with every line break as <c>\n</c>.
    /// </summary>
    required public SessionText Text { get; init; }

    /// <summary>
    /// Gets the ending of every line break in <see cref="Text"/>.
    /// </summary>
    required public LineEndings LineEndings { get; init; }
}
