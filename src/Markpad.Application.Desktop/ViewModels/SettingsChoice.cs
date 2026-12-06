namespace Markpad.Application.Desktop.ViewModels;

/// <summary>
/// How the user closed the settings window. Cancel comes first, so a window closed any other way changes nothing.
/// </summary>
internal enum SettingsChoice
{
    /// <summary>
    /// Change nothing.
    /// </summary>
    Cancel,

    /// <summary>
    /// Save the settings in the window.
    /// </summary>
    Save,

    /// <summary>
    /// Open <c>settings.json</c> in a tab, for the settings the window does not cover.
    /// </summary>
    EditFile,
}
