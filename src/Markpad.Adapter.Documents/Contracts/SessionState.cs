namespace Markpad.Adapter.Documents.Contracts;

using System.Collections.Immutable;

/// <summary>
/// The window's tabs as the session store keeps them in <c>session.json</c> (docs/SDD.md section 5.6).
/// </summary>
public sealed record SessionState
{
    /// <summary>
    /// No tabs: what a first start, or a missing or unreadable store, restores.
    /// </summary>
    public static readonly SessionState Empty = new SessionState { Tabs = [] };

    /// <summary>
    /// Gets the tabs, in the order the tab strip shows them.
    /// </summary>
    required public ImmutableArray<TabState> Tabs { get; init; }

    /// <summary>
    /// Gets the selected tab, or <see langword="null"/> when there are no tabs.
    /// </summary>
    public TabId? Selected { get; init; }
}
