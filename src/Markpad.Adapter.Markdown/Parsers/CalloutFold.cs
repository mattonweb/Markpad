namespace Markpad.Adapter.Markdown.Parsers;

/// <summary>
/// Whether a callout folds, from the <c>-</c> or <c>+</c> after its kind (PRD OBS-4).
/// </summary>
internal enum CalloutFold
{
    /// <summary>
    /// It does not fold.
    /// </summary>
    None,

    /// <summary>
    /// It folds and starts collapsed, written <c>[!kind]-</c>.
    /// </summary>
    Collapsed,

    /// <summary>
    /// It folds and starts expanded, written <c>[!kind]+</c>.
    /// </summary>
    Expanded,
}
