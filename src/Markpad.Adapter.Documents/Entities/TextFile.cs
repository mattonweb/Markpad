namespace Markpad.Adapter.Documents.Entities;

using System.Collections.Immutable;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// <c>tabs/&lt;TabId&gt;.json</c> as it is written: a tab's unsaved text and the format it is saved in.
/// </summary>
internal sealed record TextFile
{
    /// <summary>
    /// Gets the file's format, which is <see cref="SessionFile.CurrentFormat"/> when this version wrote it.
    /// </summary>
    required public int Format { get; init; }

    /// <summary>
    /// Gets the session text, whose lines are joined with <c>\n</c>.
    /// </summary>
    required public string Text { get; init; }

    /// <summary>
    /// Gets the code page the text is saved in.
    /// </summary>
    required public int CodePage { get; init; }

    /// <summary>
    /// Gets a value indicating whether the saved file starts with a byte-order mark.
    /// </summary>
    required public bool ByteOrderMark { get; init; }

    /// <summary>
    /// Gets the ending of each line break, as runs.
    /// </summary>
    required public ImmutableArray<EndingEntry> LineEndings { get; init; }

    /// <summary>
    /// Gets the ending the next new line takes, or <see langword="null"/> in a file written before Markpad kept it.
    /// </summary>
    public LineEnding? NextEnding { get; init; }
}
