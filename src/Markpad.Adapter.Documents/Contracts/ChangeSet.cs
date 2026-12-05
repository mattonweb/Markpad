namespace Markpad.Adapter.Documents.Contracts;

using System.Collections.Immutable;

/// <summary>
/// The changes one batch of editing made, as the editor sends them: every range refers to the document before
/// the batch, and the ranges are in order and do not overlap (docs/SDD.md section 5.3).
/// </summary>
public sealed record ChangeSet
{
    /// <summary>
    /// Gets the changes, in document order.
    /// </summary>
    required public ImmutableArray<TextChange> Changes { get; init; }
}
