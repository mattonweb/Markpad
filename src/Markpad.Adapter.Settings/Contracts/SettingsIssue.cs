namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// A key in <c>settings.json</c> that Markpad ignored, and why (PRD UI-3).
/// </summary>
public sealed record SettingsIssue
{
    /// <summary>
    /// Gets the key.
    /// </summary>
    required public SettingKey Key { get; init; }

    /// <summary>
    /// Gets why it was ignored, as a phrase that follows the key's name, such as <c>must be true or false</c>.
    /// </summary>
    required public string Reason { get; init; }
}
