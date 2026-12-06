namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// How writing <c>settings.json</c> went.
/// </summary>
public enum SettingsSaveStatus
{
    /// <summary>
    /// The settings are on disk and in effect.
    /// </summary>
    Saved,

    /// <summary>
    /// The file is not a JSON object, so it was left as it is (PRD UI-3).
    /// </summary>
    Unreadable,

    /// <summary>
    /// Windows refused the write, and the previous file remains.
    /// </summary>
    Failed,
}
