namespace Markpad.Application.Desktop.ViewModels;

/// <summary>
/// The parts of the window that commands change besides the page: the tab strip and the notice bar.
/// </summary>
internal sealed record WindowBars
{
    /// <summary>
    /// Gets the tab strip.
    /// </summary>
    required public TabStripViewModel Tabs { get; init; }

    /// <summary>
    /// Gets the notice bar.
    /// </summary>
    required public NoticeBarViewModel Notice { get; init; }
}
