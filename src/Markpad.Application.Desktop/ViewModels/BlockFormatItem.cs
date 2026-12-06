namespace Markpad.Application.Desktop.ViewModels;

using Markpad.Application.Desktop.Bridge;

/// <summary>
/// One entry in the toolbar's block format list: normal text or a heading level, and the command that makes it.
/// </summary>
internal sealed record BlockFormatItem
{
    /// <summary>
    /// Gets the command that makes the selected lines this kind.
    /// </summary>
    required public FormatCommand Command { get; init; }

    /// <summary>
    /// Gets the name the list shows.
    /// </summary>
    required public string Label { get; init; }
}
