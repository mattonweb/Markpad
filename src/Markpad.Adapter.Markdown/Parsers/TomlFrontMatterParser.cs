namespace Markpad.Adapter.Markdown.Parsers;

using System;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Syntax;

/// <summary>
/// Parses TOML front matter: a <c>+++</c> line as the document's first line, the TOML, and a closing <c>+++</c> line,
/// as Hugo writes it. A first line of <c>+++</c> with no closing line later is not front matter, and stays text, as
/// Markdig does for YAML's <c>---</c>.
/// </summary>
internal sealed class TomlFrontMatterParser : BlockParser
{
    /// <summary>
    /// The line that opens and closes the front matter.
    /// </summary>
    private const string Fence = "+++";

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TomlFrontMatterParser"/> class.
    /// </summary>
    public TomlFrontMatterParser()
    {
        this.OpeningCharacters = ['+'];
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public override BlockState TryOpen(BlockProcessor processor)
    {
        ArgumentNullException.ThrowIfNull(processor);
        StringSlice line = processor.Line;
        if (processor.LineIndex != 0 || processor.IsCodeIndent || !IsFence(line)
            || !HasClosingFence(line.Text, line.End + 1))
        {
            return BlockState.None;
        }

        processor.NewBlocks.Push(new TomlFrontMatterBlock(this)
        {
            Span = new SourceSpan(line.Start, line.End),
            Line = processor.LineIndex,
            Column = processor.Column,
        });
        return BlockState.ContinueDiscard;
    }

    /// <inheritdoc/>
    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        ArgumentNullException.ThrowIfNull(processor);
        ArgumentNullException.ThrowIfNull(block);
        StringSlice line = processor.Line;
        block.UpdateSpanEnd(line.End);
        if (IsFence(line))
        {
            return BlockState.BreakDiscard;
        }

        // The TOML keeps its indentation, as a code block's lines do.
        processor.GoToColumn(processor.ColumnBeforeIndent);
        return BlockState.Continue;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Tells whether a line is <c>+++</c>, with nothing after it but spaces.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns><see langword="true"/> for a fence.</returns>
    private static bool IsFence(StringSlice line)
    {
        return line.Length > 0 && IsFence(line.Text.AsSpan(line.Start, line.Length));
    }

    /// <summary>
    /// Tells whether a line's text is <c>+++</c>, with nothing after it but spaces or a line break.
    /// </summary>
    /// <param name="text">The line's text.</param>
    /// <returns><see langword="true"/> for a fence.</returns>
    private static bool IsFence(ReadOnlySpan<char> text)
    {
        return text.TrimEnd().SequenceEqual(Fence);
    }

    /// <summary>
    /// Tells whether a later line closes the front matter, so a lone <c>+++</c> at the top is left as text.
    /// </summary>
    /// <param name="text">The document's text.</param>
    /// <param name="from">Where the line after the opening fence starts, or its line break.</param>
    /// <returns><see langword="true"/> when a closing fence follows.</returns>
    private static bool HasClosingFence(string text, int from)
    {
        int start = from;
        while (start < text.Length)
        {
            int end = text.IndexOf('\n', start);
            int stop = end < 0 ? text.Length : end;
            if (IsFence(text.AsSpan(start, stop - start)))
            {
                return true;
            }

            start = end < 0 ? text.Length : end + 1;
        }

        return false;
    }

    #endregion
}
