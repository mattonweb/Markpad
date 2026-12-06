namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// The mode a Markdown file opens in: the <c>openMode</c> setting (PRD OPEN-7).
/// </summary>
public enum OpenMode
{
    /// <summary>
    /// Live Preview, written <c>live</c>: the default.
    /// </summary>
    LivePreview,

    /// <summary>
    /// The rendered document, read-only, written <c>read</c>.
    /// </summary>
    Read,

    /// <summary>
    /// The Markdown source, written <c>source</c>.
    /// </summary>
    Source,
}
