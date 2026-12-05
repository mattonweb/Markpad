namespace Markpad.Application.Desktop.ViewModels;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// A Live Preview map sent to the page: its tab, the version it was made from, and the part of the text it covers.
/// </summary>
internal sealed record SentMap
{
    /// <summary>
    /// Gets the tab.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the version of the text the map was made from.
    /// </summary>
    required public TextVersion Version { get; init; }

    /// <summary>
    /// Gets the part of the text the map covers.
    /// </summary>
    required public SourceRange Covered { get; init; }

    /// <summary>
    /// Gets whether the map covers a view.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <returns><see langword="true"/> when the whole view lies inside what the map covers.</returns>
    public bool Covers(SourceRange view)
    {
        return view.From.Value >= this.Covered.From.Value && view.To.Value <= this.Covered.To.Value;
    }
}
