namespace Markpad.Adapter.Documents.Contracts;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

/// <summary>
/// The ending of every line break in a document, in order, stored as runs of lines that end the same way. The session
/// text joins lines with <c>\n</c> alone; these say what each <c>\n</c> was on disk, so a mixed file stays mixed and
/// an unedited file is written back byte for byte (docs/SDD.md section 5.1).
/// </summary>
public sealed class LineEndings : IEquatable<LineEndings>
{
    /// <summary>
    /// No line breaks: a document of one line.
    /// </summary>
    public static readonly LineEndings None = new LineEndings([]);

    /// <summary>
    /// Initializes a new instance of the <see cref="LineEndings"/> class. Neighboring runs that end the same way are
    /// merged, so two values that describe the same endings are equal.
    /// </summary>
    /// <param name="runs">The runs, in document order.</param>
    /// <param name="first">The ending the first line break takes when there are no runs, CRLF unless given.</param>
    public LineEndings(IEnumerable<LineEndingRun> runs, LineEnding first = LineEnding.CarriageReturnLineFeed)
    {
        ArgumentNullException.ThrowIfNull(runs);
        ImmutableArray<LineEndingRun>.Builder merged = ImmutableArray.CreateBuilder<LineEndingRun>();
        foreach (LineEndingRun run in runs.Where(static run => run.Count.Value > 0))
        {
            Merge(merged, run);
        }

        this.Runs = merged.ToImmutable();
        this.Breaks = new LineCount(this.Runs.Sum(static run => run.Count.Value));
        this.Predominant = this.Runs.IsEmpty
            ? null
            : this.Runs
                .GroupBy(static run => run.Ending)
                .OrderByDescending(static group => group.Sum(static run => run.Count.Value))
                .ThenBy(static group => group.Key)
                .First()
                .Key;
        this.Next = this.Predominant ?? first;
    }

    /// <summary>
    /// Gets the runs, in document order, with no two neighbors ending the same way.
    /// </summary>
    public ImmutableArray<LineEndingRun> Runs { get; }

    /// <summary>
    /// Gets the number of line breaks, which is the number of <c>\n</c> characters in the session text.
    /// </summary>
    public LineCount Breaks { get; }

    /// <summary>
    /// Gets the most common ending, or <see langword="null"/> when the document has no line breaks.
    /// </summary>
    public LineEnding? Predominant { get; }

    /// <summary>
    /// Gets the ending new lines take, which the status bar shows: the most common one, or in a document with no line
    /// breaks the one chosen for its first.
    /// </summary>
    public LineEnding Next { get; }

    /// <summary>
    /// Says whether two documents' line breaks end the same way, and their next one would too.
    /// </summary>
    /// <param name="other">The other endings.</param>
    /// <returns>Whether the runs and <see cref="Next"/> are the same.</returns>
    public bool Equals(LineEndings? other)
    {
        return other is not null && this.Next == other.Next && this.WritesAs(other);
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        return this.Equals(obj as LineEndings);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        HashCode hash = default;
        foreach (LineEndingRun run in this.Runs)
        {
            hash.Add(run);
        }

        return hash.ToHashCode();
    }

    /// <summary>
    /// Says whether two documents' line breaks are written the same. <see cref="Next"/> does not count, as it is not
    /// in the file: two texts with no line breaks are written the same whatever their next one would be.
    /// </summary>
    /// <param name="other">The other endings.</param>
    /// <returns>Whether the runs are the same.</returns>
    public bool WritesAs(LineEndings other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return this.Runs.SequenceEqual(other.Runs);
    }

    /// <summary>
    /// Adds a run to the end, merging it with the last run when both end the same way.
    /// </summary>
    /// <param name="merged">The runs so far.</param>
    /// <param name="run">The run to add.</param>
    private static void Merge(ImmutableArray<LineEndingRun>.Builder merged, LineEndingRun run)
    {
        if (merged.Count == 0 || merged[merged.Count - 1].Ending != run.Ending)
        {
            merged.Add(run);
            return;
        }

        LineEndingRun last = merged[merged.Count - 1];
        merged[merged.Count - 1] = new LineEndingRun
        {
            Ending = last.Ending,
            Count = new LineCount(last.Count.Value + run.Count.Value),
        };
    }
}
