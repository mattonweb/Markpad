namespace Markpad.Adapter.Markdown.DTOs;

using AngleSharp.Dom;

/// <summary>
/// One of the paragraphs Word writes a list as, with what its styles say about its place in the list.
/// </summary>
internal sealed record WordListItem
{
    /// <summary>
    /// Gets the paragraph.
    /// </summary>
    required public IElement Element { get; init; }

    /// <summary>
    /// Gets the number Word's styles give its list; paragraphs with different numbers are different lists.
    /// </summary>
    required public int List { get; init; }

    /// <summary>
    /// Gets its level in the list, from 1.
    /// </summary>
    required public int Level { get; init; }

    /// <summary>
    /// Gets a value indicating whether its level is bulleted rather than numbered.
    /// </summary>
    required public bool Bulleted { get; init; }
}
