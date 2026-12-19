namespace Markpad.Application.Desktop.Views;

using Avalonia;
using Markpad.Application.Desktop.ViewModels;

/// <summary>
/// A tab dragged out of its place in a tab strip, and the screen point where the drag ended.
/// </summary>
internal sealed record TabDrop
{
    /// <summary>
    /// Gets the dragged tab.
    /// </summary>
    required public TabViewModel Tab { get; init; }

    /// <summary>
    /// Gets where the drag ended, in screen pixels.
    /// </summary>
    required public PixelPoint Point { get; init; }
}
