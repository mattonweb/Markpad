namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// The window's and the page's theme: the <c>theme</c> setting (PRD UI-1).
/// </summary>
public enum ThemeChoice
{
    /// <summary>
    /// Light or dark as Windows is, written <c>system</c>: the default.
    /// </summary>
    System,

    /// <summary>
    /// Always light, written <c>light</c>.
    /// </summary>
    Light,

    /// <summary>
    /// Always dark, written <c>dark</c>.
    /// </summary>
    Dark,
}
