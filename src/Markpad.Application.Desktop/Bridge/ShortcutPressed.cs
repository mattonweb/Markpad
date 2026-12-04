namespace Markpad.Application.Desktop.Bridge;

/// <summary>
/// The user pressed an app shortcut while the page had focus. Keystrokes then reach the page, not the window.
/// </summary>
internal sealed record ShortcutPressed : PageMessage
{
    /// <summary>
    /// Gets the command the shortcut runs.
    /// </summary>
    required public ShortcutCommand Command { get; init; }
}
