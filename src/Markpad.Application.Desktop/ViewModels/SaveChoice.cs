namespace Markpad.Application.Desktop.ViewModels;

/// <summary>
/// The user's answer when closing a tab with unsaved changes (PRD SESS-4). Cancel comes first, so a prompt closed
/// any other way keeps the tab.
/// </summary>
internal enum SaveChoice
{
    /// <summary>
    /// Keep the tab open.
    /// </summary>
    Cancel,

    /// <summary>
    /// Save the tab, then close it.
    /// </summary>
    Save,

    /// <summary>
    /// Close the tab and discard its changes.
    /// </summary>
    DontSave,
}
