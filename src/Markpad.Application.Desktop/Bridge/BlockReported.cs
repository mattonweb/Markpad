namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The kind of line the cursor is on, after it changes, which the toolbar's block format list shows.
/// </summary>
internal sealed record BlockReported : PageMessage
{
    /// <summary>
    /// Gets the tab.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the command that makes a line of this kind: <see cref="FormatCommand.Paragraph"/>, or a heading's.
    /// </summary>
    required public FormatCommand Format { get; init; }
}
