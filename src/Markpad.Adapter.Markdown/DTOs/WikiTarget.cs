namespace Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// What a wikilink or an embed names, split as Obsidian splits <c>[[path#fragment|label]]</c>.
/// </summary>
internal sealed record WikiTarget
{
    /// <summary>
    /// Gets the target as written before any label, such as <c>Seed list#Tomatoes</c>, which a link shows when it
    /// has no label.
    /// </summary>
    required public string Written { get; init; }

    /// <summary>
    /// Gets the note or file named, such as <c>Seed list</c> or <c>beds/east.png</c>; empty for a heading or block
    /// in the same document.
    /// </summary>
    required public string Path { get; init; }

    /// <summary>
    /// Gets the heading or block named after <c>#</c>, such as <c>Tomatoes</c> or <c>^frost-dates</c>, or
    /// <see langword="null"/> when there is none.
    /// </summary>
    public string? Fragment { get; init; }

    /// <summary>
    /// Gets the text after <c>|</c>, or <see langword="null"/> when there is none. For an image embed it may be a
    /// size, such as <c>300</c> or <c>300x200</c>.
    /// </summary>
    public string? Label { get; init; }
}
