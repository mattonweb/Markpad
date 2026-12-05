namespace Markpad.Adapter.Markdown.Parsers;

using Markdig.Parsers;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// A paragraph that holds only an embed of a note, such as <c>![[Seed list#Tomatoes]]</c>, drawn as the note's
/// rendered text (PRD OBS-7).
/// </summary>
internal sealed class NoteEmbedBlock : LeafBlock
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NoteEmbedBlock"/> class.
    /// </summary>
    /// <param name="parser">The parser of the paragraph it replaces.</param>
    public NoteEmbedBlock(BlockParser? parser)
        : base(parser)
    {
        this.ProcessInlines = false;
    }

    /// <summary>
    /// Gets what the embed names.
    /// </summary>
    required public WikiTarget Target { get; init; }
}
