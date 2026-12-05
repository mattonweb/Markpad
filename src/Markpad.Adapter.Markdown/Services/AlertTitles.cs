namespace Markpad.Adapter.Markdown.Services;

using System;

/// <summary>
/// The title a callout shows when it has none of its own: its kind as written, with a capital first letter and the
/// rest in lowercase, as Obsidian shows it. GitHub's alerts get the titles GitHub shows, such as <c>Note</c>.
/// </summary>
internal static class AlertTitles
{
    #region Public Methods

    /// <summary>
    /// Gives the default title for a callout's kind.
    /// </summary>
    /// <param name="kind">The kind as written, such as <c>NOTE</c> or <c>faq</c>.</param>
    /// <returns>The title.</returns>
    public static string Of(string kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        return kind.Length == 0 ? kind : char.ToUpperInvariant(kind[0]) + kind.Substring(1).ToLowerInvariant();
    }

    #endregion
}
