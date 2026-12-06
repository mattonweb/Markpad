namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The page reports a tab's cursor and word counts for the status bar (PRD EDIT-9), after each pause in typing or
/// moving the cursor, and once when Read mode shows the tab.
/// </summary>
internal sealed record StatusReported : PageMessage
{
    /// <summary>
    /// Gets the tab.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets where the main cursor is.
    /// </summary>
    required public CursorPlace Cursor { get; init; }

    /// <summary>
    /// Gets the words in the document.
    /// </summary>
    required public WordCount Words { get; init; }

    /// <summary>
    /// Gets the words in the main selection, or <see langword="null"/> when nothing is selected.
    /// </summary>
    public WordCount? SelectedWords { get; init; }
}
