namespace Markpad.Adapter.Markdown.Parsers;

using System;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Syntax;

/// <summary>
/// Parses a tag, written <c>#tag</c> or <c>#nested/tag</c> (PRD OBS-8). As in Obsidian, a tag follows a space or
/// starts a line, holds letters, digits, <c>_</c>, <c>-</c> and <c>/</c>, and is not all digits, so <c>#12</c> and
/// <c>C#</c> stay text. A heading needs a space after its <c>#</c>, so <c>#tag</c> at the start of a line is a tag.
/// </summary>
internal sealed class TagParser : InlineParser
{
    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TagParser"/> class.
    /// </summary>
    public TagParser()
    {
        this.OpeningCharacters = ['#'];
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public override bool Match(InlineProcessor processor, ref StringSlice slice)
    {
        ArgumentNullException.ThrowIfNull(processor);
        string text = slice.Text;
        int start = slice.Start;
        if (start > 0 && !char.IsWhiteSpace(text[start - 1]))
        {
            return false;
        }

        int end = start + 1;
        bool named = false;
        while (end <= slice.End && IsTagCharacter(text[end]))
        {
            named |= !char.IsAsciiDigit(text[end]);
            end++;
        }

        if (!named)
        {
            return false;
        }

        int from = processor.GetSourcePosition(start, out int line, out int column);
        processor.Inline = new TagInline
        {
            Text = text.Substring(start, end - start),
            Span = new SourceSpan(from, from + (end - start) - 1),
            Line = line,
            Column = column,
        };
        slice.Start = end;
        return true;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Tells whether a character may be part of a tag.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for a letter, a digit, <c>_</c>, <c>-</c> or <c>/</c>.</returns>
    private static bool IsTagCharacter(char character)
    {
        return char.IsLetterOrDigit(character) || character == '_' || character == '-' || character == '/';
    }

    #endregion
}
