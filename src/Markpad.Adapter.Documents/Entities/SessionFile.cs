namespace Markpad.Adapter.Documents.Entities;

using System.Collections.Immutable;

/// <summary>
/// <c>session.json</c> as it is written: the tab list in a form <c>System.Text.Json</c> reads and writes.
/// </summary>
internal sealed record SessionFile
{
    /// <summary>
    /// The format this version of Markpad writes. A file in another format is not read.
    /// </summary>
    public const int CurrentFormat = 1;

    /// <summary>
    /// Gets the file's format.
    /// </summary>
    required public int Format { get; init; }

    /// <summary>
    /// Gets the tabs, in tab-strip order.
    /// </summary>
    required public ImmutableArray<TabEntry> Tabs { get; init; }

    /// <summary>
    /// Gets the selected tab's identifier, or <see langword="null"/> when there are no tabs.
    /// </summary>
    public string? Selected { get; init; }
}
