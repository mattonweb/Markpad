namespace Markpad.Adapter.Markdown.Services;

using System;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Finds lines in front matter text, whose lines end with <c>\n</c> alone, as session text's do.
/// </summary>
internal static class FrontMatterLines
{
    #region Public Methods

    /// <summary>
    /// Gets the whole lines text from one index to another takes, each with its newline: from the start of the first
    /// line to the start of the line after the last. The text's last line has no newline of its own, so its range ends
    /// one past the text, where the closing fence's line starts.
    /// </summary>
    /// <param name="text">The front matter text.</param>
    /// <param name="from">The first index.</param>
    /// <param name="to">The index after the last character.</param>
    /// <returns>The lines.</returns>
    public static SourceRange Lines(string text, int from, int to)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Range(LineStart(text, from), NextLineStart(text, Math.Max(to - 1, from)));
    }

    /// <summary>
    /// Gets the start of the line an index is on.
    /// </summary>
    /// <param name="text">The front matter text.</param>
    /// <param name="index">The index.</param>
    /// <returns>The line's start.</returns>
    public static int LineStart(string text, int index)
    {
        ArgumentNullException.ThrowIfNull(text);
        return index == 0 ? 0 : text.LastIndexOf('\n', index - 1) + 1;
    }

    /// <summary>
    /// Gets the start of the line after the one an index is on, which is one past the text for its last line.
    /// </summary>
    /// <param name="text">The front matter text.</param>
    /// <param name="index">The index.</param>
    /// <returns>The next line's start.</returns>
    public static int NextLineStart(string text, int index)
    {
        ArgumentNullException.ThrowIfNull(text);
        int end = text.IndexOf('\n', Math.Min(index, text.Length));
        return (end < 0 ? text.Length : end) + 1;
    }

    /// <summary>
    /// Gets where the text's content ends, before any blank lines at its end.
    /// </summary>
    /// <param name="text">The front matter text.</param>
    /// <returns>The index after its last character that is not white space.</returns>
    public static int ContentEnd(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.TrimEnd().Length;
    }

    /// <summary>
    /// Tells whether a range of the text is on one line.
    /// </summary>
    /// <param name="text">The front matter text.</param>
    /// <param name="from">The range's start.</param>
    /// <param name="to">The range's end.</param>
    /// <returns><see langword="true"/> when it holds no newline.</returns>
    public static bool IsOneLine(string text, int from, int to)
    {
        ArgumentNullException.ThrowIfNull(text);
        return !text.AsSpan(from, to - from).Contains('\n');
    }

    /// <summary>
    /// Makes a range from two indexes.
    /// </summary>
    /// <param name="from">The start.</param>
    /// <param name="to">The end.</param>
    /// <returns>The range.</returns>
    public static SourceRange Range(int from, int to)
    {
        return new SourceRange(new SourceOffset(from), new SourceOffset(to));
    }

    #endregion
}
