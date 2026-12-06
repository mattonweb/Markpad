namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// What a new untitled tab holds: the <c>newTabMode</c> setting (PRD TAB-2).
/// </summary>
public enum NewTabMode
{
    /// <summary>
    /// Markdown, in the mode <see cref="AppSettings.OpenMode"/> names, written <c>markdown</c>: the default.
    /// </summary>
    Markdown,

    /// <summary>
    /// Plain text, written <c>plain</c>.
    /// </summary>
    Plain,
}
