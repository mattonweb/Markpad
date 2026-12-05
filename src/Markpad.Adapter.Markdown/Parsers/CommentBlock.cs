namespace Markpad.Adapter.Markdown.Parsers;

using Markdig.Parsers;
using Markdig.Syntax;

/// <summary>
/// A comment that starts a line with <c>%%</c> and runs to the line that closes it, or to the end of the document
/// when nothing does, as in Obsidian. It is never rendered (PRD OBS-6).
/// </summary>
internal sealed class CommentBlock : LeafBlock
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CommentBlock"/> class.
    /// </summary>
    /// <param name="parser">The parser that opened it.</param>
    public CommentBlock(BlockParser parser)
        : base(parser)
    {
        this.ProcessInlines = false;
    }
}
