namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Where one render's wikilinks and embeds resolve from, and how deep in note embeds it is (PRD OBS-2, OBS-7).
/// </summary>
internal sealed record LinkScope
{
    /// <summary>
    /// Gets the note whose text is being rendered, which links resolve from, or <see langword="null"/> for a
    /// document not yet saved.
    /// </summary>
    required public DocumentLocation? Location { get; init; }

    /// <summary>
    /// Gets the document the HTML is shown for, whose folder every address in it is relative to. It differs from
    /// <see cref="Location"/> inside a note embed.
    /// </summary>
    required public DocumentLocation? Page { get; init; }

    /// <summary>
    /// Gets the notes that embed this one, the shown document first: an embed of any of them would be a cycle.
    /// </summary>
    required public FilePath[] Embedders { get; init; }
}
