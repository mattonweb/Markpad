namespace Markpad.Adapter.Markdown.Services;

/// <summary>
/// The titles GitHub shows for its alert kinds, shared by Read mode and Live Preview.
/// </summary>
internal static class AlertTitles
{
    #region Public Methods

    /// <summary>
    /// Gives the title GitHub shows for an alert kind.
    /// </summary>
    /// <param name="kind">The alert's kind as written, such as <c>NOTE</c>.</param>
    /// <returns>The title.</returns>
    public static string Of(string kind)
    {
        return kind.ToUpperInvariant() switch
        {
            "NOTE" =>
                "Note",
            "TIP" =>
                "Tip",
            "IMPORTANT" =>
                "Important",
            "WARNING" =>
                "Warning",
            "CAUTION" =>
                "Caution",
            _ =>
                kind,
        };
    }

    #endregion
}
