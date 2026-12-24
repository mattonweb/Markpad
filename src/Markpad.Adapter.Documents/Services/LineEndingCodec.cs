namespace Markpad.Adapter.Documents.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Separates a file's text into session text, where every line break is <c>\n</c>, and the ending each break had; and
/// joins the two back into the text as it is written to disk (docs/SDD.md section 5.1).
/// </summary>
internal static class LineEndingCodec
{
    #region Public Methods

    /// <summary>
    /// Splits text as decoded from disk. A carriage return followed by a line feed is one CRLF break; a carriage
    /// return alone is a CR break.
    /// </summary>
    /// <param name="raw">The decoded text.</param>
    /// <returns>The session text and its line endings.</returns>
    public static DocumentText Split(string raw)
    {
        ArgumentNullException.ThrowIfNull(raw);
        StringBuilder text = new StringBuilder(raw.Length);
        List<LineEnding> endings = [];
        int index = 0;
        while (index < raw.Length)
        {
            index += AppendNext(raw, index, text, endings);
        }

        return new DocumentText { Text = new SessionText(text.ToString()), LineEndings = ToRuns(endings) };
    }

    /// <summary>
    /// Joins session text and its line endings into the text written to disk. A break with no recorded ending, which
    /// a consistent document never has, takes the most common ending.
    /// </summary>
    /// <param name="document">The session text and its line endings.</param>
    /// <returns>The text with its original line breaks.</returns>
    public static string Join(DocumentText document)
    {
        ArgumentNullException.ThrowIfNull(document);
        string text = document.Text.Value;
        LineEnding[] endings = Expand(document.LineEndings);
        LineEnding spare = document.LineEndings.Next;
        StringBuilder raw = new StringBuilder(text.Length + endings.Length);
        int start = 0;
        int lineBreak = text.IndexOf('\n', StringComparison.Ordinal);
        int count = 0;
        while (lineBreak >= 0)
        {
            raw.Append(text, start, lineBreak - start);
            raw.Append(Characters(count < endings.Length ? endings[count] : spare));
            count++;
            start = lineBreak + 1;
            lineBreak = text.IndexOf('\n', start);
        }

        return raw.Append(text, start, text.Length - start).ToString();
    }

    /// <summary>
    /// Lists the ending of every line break, one entry per break.
    /// </summary>
    /// <param name="endings">The runs.</param>
    /// <returns>The endings in document order.</returns>
    public static LineEnding[] Expand(LineEndings endings)
    {
        ArgumentNullException.ThrowIfNull(endings);
        return endings.Runs.SelectMany(static run => Enumerable.Repeat(run.Ending, run.Count.Value)).ToArray();
    }

    /// <summary>
    /// Compresses a list of endings, one per break, into runs.
    /// </summary>
    /// <param name="endings">The endings in document order.</param>
    /// <param name="first">The ending the first line break takes when there are none, CRLF unless given.</param>
    /// <returns>The runs.</returns>
    public static LineEndings ToRuns(
        IEnumerable<LineEnding> endings,
        LineEnding first = LineEnding.CarriageReturnLineFeed)
    {
        ArgumentNullException.ThrowIfNull(endings);
        IEnumerable<LineEndingRun> runs = endings.Select(static ending => new LineEndingRun
        {
            Ending = ending,
            Count = new LineCount(1),
        });
        return new LineEndings(runs, first);
    }

    /// <summary>
    /// Gets the characters a line ending is written as.
    /// </summary>
    /// <param name="ending">The ending.</param>
    /// <returns>The characters.</returns>
    public static string Characters(LineEnding ending)
    {
        return ending switch
        {
            LineEnding.LineFeed =>
                "\n",
            LineEnding.CarriageReturn =>
                "\r",
            _ =>
                "\r\n",
        };
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Copies the next character of the decoded text, or the next line break as <c>\n</c> with its ending recorded.
    /// </summary>
    /// <param name="raw">The decoded text.</param>
    /// <param name="index">Where the next character is.</param>
    /// <param name="text">The session text so far.</param>
    /// <param name="endings">The endings so far.</param>
    /// <returns>How many characters were consumed: two for CRLF, otherwise one.</returns>
    private static int AppendNext(string raw, int index, StringBuilder text, List<LineEnding> endings)
    {
        char next = raw[index];
        if (next != '\r' && next != '\n')
        {
            text.Append(next);
            return 1;
        }

        bool crlf = next == '\r' && index + 1 < raw.Length && raw[index + 1] == '\n';
        LineEnding ending = next == '\n' ? LineEnding.LineFeed : LineEnding.CarriageReturn;
        endings.Add(crlf ? LineEnding.CarriageReturnLineFeed : ending);
        text.Append('\n');
        return crlf ? 2 : 1;
    }

    #endregion
}
