namespace Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Applies the editor's change sets to a document's text and its line endings together (docs/SDD.md section 5.3).
/// </summary>
public interface IChangeApplier
{
    /// <summary>
    /// Applies a change set. Lines a change does not touch keep their endings; a replaced range keeps the endings of
    /// as many of its line breaks as the new text has, and any further new line takes the document's most common
    /// ending, or CRLF in a document with none. Saving then changes only the lines that were edited (PRD LIVE-5).
    /// </summary>
    /// <param name="current">The text the change set was made against.</param>
    /// <param name="changes">The change set.</param>
    /// <returns>The changed text, or <see langword="null"/> when a range is out of order or outside the text, which
    /// means the editor's copy has drifted and needs a resync.</returns>
    DocumentText? Apply(DocumentText current, ChangeSet changes);
}
