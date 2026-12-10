namespace Markpad.Application.Desktop.ViewModels;

using System;
using CommunityToolkit.Mvvm.Input;
using Markpad.Application.Desktop.Bridge;

/// <summary>
/// Runs the app commands the page forwards, because the page had the keyboard focus when their shortcut was pressed.
/// </summary>
internal static class ShortcutRunner
{
    /// <summary>
    /// Runs the window's command for a shortcut, when it can run now.
    /// </summary>
    /// <param name="window">The window's view model, which holds the commands.</param>
    /// <param name="command">The shortcut's command.</param>
    public static void Run(MainWindowViewModel window, ShortcutCommand command)
    {
        ArgumentNullException.ThrowIfNull(window);
        IRelayCommand action = command switch
        {
            ShortcutCommand.Save => window.Commands.SaveCommand,
            ShortcutCommand.SaveAs => window.Commands.SaveAsCommand,
            ShortcutCommand.NewTab => window.Commands.NewTabCommand,
            ShortcutCommand.CloseTab => window.Commands.CloseTabCommand,
            ShortcutCommand.NextTab => window.TabStrip.NextTabCommand,
            ShortcutCommand.PreviousTab => window.TabStrip.PreviousTabCommand,
            ShortcutCommand.ToggleMode => window.Commands.ToggleModeCommand,
            ShortcutCommand.ToggleSource => window.Commands.ToggleSourceCommand,
            ShortcutCommand.Settings => window.Menu.OpenSettingsCommand,
            ShortcutCommand.Print => window.Printing.PrintCommand,
            ShortcutCommand.ZoomIn => window.Zoom.ZoomInCommand,
            ShortcutCommand.ZoomOut => window.Zoom.ZoomOutCommand,
            _ => window.Commands.OpenFileCommand,
        };
        if (action.CanExecute(null))
        {
            action.Execute(null);
        }
    }
}
