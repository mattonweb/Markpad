namespace Markpad.Adapter.Markdown.Parsers;

using Markdig.Syntax.Inlines;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// An embed, written <c>![[picture.png|300]]</c> or <c>![[Note#Heading]]</c> (PRD OBS-3, OBS-7). An embed of a note
/// that stands alone in its paragraph becomes a <see cref="NoteEmbedBlock"/>; anywhere else it shows as a link.
/// </summary>
internal sealed class EmbedInline : LeafInline
{
    /// <summary>
    /// Gets what the embed names.
    /// </summary>
    required public WikiTarget Target { get; init; }

    /// <summary>
    /// Gets a value indicating whether the target's extension is an image's.
    /// </summary>
    required public bool IsImage { get; init; }
}
