namespace Markpad.Adapter.Documents.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Applies change sets to a document's text and its line endings together (docs/SDD.md section 5.3).
/// </summary>
internal sealed class ChangeApplier : IChangeApplier
{
    /// <summary>
    /// The ending new lines take in a document with no line breaks to copy: the Windows ending.
    /// </summary>
    private const LineEnding NewDocumentEnding = LineEnding.CarriageReturnLineFeed;

    #region Public Methods

    /// <inheritdoc/>
    public DocumentText? Apply(DocumentText current, ChangeSet changes)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(changes);
        string text = current.Text.Value;
        if (!InOrderAndInside(changes, text.Length))
        {
            return null;
        }

        List<LineEnding> endings = LineEndingCodec.Expand(current.LineEndings).ToList();
        LineEnding added = current.LineEndings.Predominant ?? NewDocumentEnding;
        StringBuilder result = new StringBuilder(text.Length);
        int copied = 0;
        int breakIndex = 0;
        foreach (TextChange change in changes.Changes)
        {
            int from = change.From.Value;
            int to = change.To.Value;
            string inserted = change.Inserted.Value;
            breakIndex += text.AsSpan(copied, from - copied).Count('\n');
            int removedBreaks = text.AsSpan(from, to - from).Count('\n');
            int insertedBreaks = inserted.AsSpan().Count('\n');
            ReplaceEndings(endings, breakIndex, removedBreaks, insertedBreaks, added);
            breakIndex += insertedBreaks;
            result.Append(text, copied, from - copied).Append(inserted);
            copied = to;
        }

        result.Append(text, copied, text.Length - copied);
        return new DocumentText
        {
            Text = new SessionText(result.ToString()),
            LineEndings = LineEndingCodec.ToRuns(endings),
        };
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Checks that every range lies inside the text, ends no earlier than it starts, and starts no earlier than the
    /// previous range ends.
    /// </summary>
    /// <param name="changes">The change set.</param>
    /// <param name="length">The text's length.</param>
    /// <returns><see langword="true"/> when the change set can be applied.</returns>
    private static bool InOrderAndInside(ChangeSet changes, int length)
    {
        bool inside = changes.Changes.All(change => change.From.Value <= change.To.Value && change.To.Value <= length);
        bool inOrder = changes.Changes
            .Zip(changes.Changes.Skip(1))
            .All(static pair => pair.First.To.Value <= pair.Second.From.Value);
        return inside && inOrder;
    }

    /// <summary>
    /// Replaces the endings of a replaced range's line breaks with those of the inserted text: the first breaks keep
    /// their endings, extra inserted breaks take the added ending, and extra removed breaks are dropped.
    /// </summary>
    /// <param name="endings">Every ending, being edited in document order.</param>
    /// <param name="index">The index of the range's first line break among all breaks in the new text.</param>
    /// <param name="removed">How many breaks the range held.</param>
    /// <param name="inserted">How many breaks the inserted text holds.</param>
    /// <param name="added">The ending extra new breaks take.</param>
    private static void ReplaceEndings(List<LineEnding> endings, int index, int removed, int inserted, LineEnding added)
    {
        int kept = Math.Min(removed, inserted);
        endings.RemoveRange(index + kept, removed - kept);
        endings.InsertRange(index + kept, Enumerable.Repeat(added, inserted - kept));
    }

    #endregion
}
