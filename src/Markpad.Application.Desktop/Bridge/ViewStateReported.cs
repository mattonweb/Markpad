namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Where a tab's cursor is and its first line in view, after the user pauses (PRD SESS-1).
/// </summary>
internal sealed record ViewStateReported : PageMessage
{
    /// <summary>
    /// Gets the tab.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the cursor's offset.
    /// </summary>
    required public TextPosition Cursor { get; init; }

    /// <summary>
    /// Gets the offset of the first line in view.
    /// </summary>
    required public TextPosition ScrollTop { get; init; }
}
