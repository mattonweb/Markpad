namespace Markpad.Application.Desktop.Bridge;

/// <summary>
/// The app commands the page forwards when their shortcut is pressed in it (docs/SDD.md section 4.3).
/// </summary>
internal enum ShortcutCommand
{
    /// <summary>
    /// Ctrl+O: open a file.
    /// </summary>
    Open,

    /// <summary>
    /// Ctrl+S: save the selected tab.
    /// </summary>
    Save,

    /// <summary>
    /// Ctrl+Shift+S: save the selected tab to a file the user chooses.
    /// </summary>
    SaveAs,

    /// <summary>
    /// Ctrl+N: open a new untitled tab.
    /// </summary>
    NewTab,

    /// <summary>
    /// Ctrl+W: close the selected tab.
    /// </summary>
    CloseTab,

    /// <summary>
    /// Ctrl+Tab: select the next tab.
    /// </summary>
    NextTab,

    /// <summary>
    /// Ctrl+Shift+Tab: select the previous tab.
    /// </summary>
    PreviousTab,

    /// <summary>
    /// Ctrl+E: switch the selected tab between Live Preview and Read.
    /// </summary>
    ToggleMode,

    /// <summary>
    /// Ctrl+Shift+E: switch the selected tab between Live Preview and Source.
    /// </summary>
    ToggleSource,

    /// <summary>
    /// Ctrl+Comma: open the settings.
    /// </summary>
    Settings,

    /// <summary>
    /// Ctrl+P: print the selected tab.
    /// </summary>
    Print,

    /// <summary>
    /// Ctrl+plus, or Ctrl and the wheel turned up: draw the document larger.
    /// </summary>
    ZoomIn,

    /// <summary>
    /// Ctrl+minus, or Ctrl and the wheel turned down: draw the document smaller.
    /// </summary>
    ZoomOut,
}
