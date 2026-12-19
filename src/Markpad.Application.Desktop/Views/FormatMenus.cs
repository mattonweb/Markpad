namespace Markpad.Application.Desktop.Views;

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.ViewModels;

/// <summary>
/// Makes the status bar's encoding and line-endings menus each time one opens, with a check on the selected tab's
/// own (PRD EDIT-10). A choice changes what the next save writes, never the text. The menus are made here, as the tab
/// list's is, because a menu flyout takes either its own items or a bound list, not both.
/// </summary>
internal static class FormatMenus
{
    #region Public Methods

    /// <summary>
    /// Shows the encoding menu above one button and the line-endings menu above the other.
    /// </summary>
    /// <param name="encoding">The button that shows the encoding; its data context is the window's view model.</param>
    /// <param name="lineEndings">The button that shows the line endings.</param>
    public static void Attach(Button encoding, Button lineEndings)
    {
        ArgumentNullException.ThrowIfNull(encoding);
        ArgumentNullException.ThrowIfNull(lineEndings);
        encoding.Click += (_, _) =>
        {
            if (encoding.DataContext is MainWindowViewModel window)
            {
                EncodingMenu(window.StatusBar, encoding).ShowAt(encoding);
            }
        };
        lineEndings.Click += (_, _) =>
        {
            if (lineEndings.DataContext is MainWindowViewModel window)
            {
                LineEndingsMenu(window.StatusBar, lineEndings).ShowAt(lineEndings);
            }
        };
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes the encoding menu: every encoding the tab can be saved in.
    /// </summary>
    /// <param name="status">The status bar.</param>
    /// <param name="button">The button, whose window holds the icons.</param>
    /// <returns>The menu.</returns>
    private static MenuFlyout EncodingMenu(StatusBarViewModel status, Button button)
    {
        MenuFlyout menu = new MenuFlyout { Placement = PlacementMode.TopEdgeAlignedRight };
        menu.Items.Add(Title("Save with encoding"));
        foreach (EncodingOption option in status.EncodingOptions())
        {
            menu.Items.Add(new MenuItem
            {
                Header = Line(option.Name, option.Matches(status.Format), button),
                Command = status.ChooseEncodingCommand,
                CommandParameter = option,
            });
        }

        return menu;
    }

    /// <summary>
    /// Makes the line-endings menu: CRLF and LF, for every line.
    /// </summary>
    /// <param name="status">The status bar.</param>
    /// <param name="button">The button, whose window holds the icons.</param>
    /// <returns>The menu.</returns>
    private static MenuFlyout LineEndingsMenu(StatusBarViewModel status, Button button)
    {
        MenuFlyout menu = new MenuFlyout { Placement = PlacementMode.TopEdgeAlignedRight };
        menu.Items.Add(Title("End every line with"));
        menu.Items.Add(Ending(status, LineEnding.CarriageReturnLineFeed, "CRLF, as Windows does", button));
        menu.Items.Add(Ending(status, LineEnding.LineFeed, "LF, as Linux and macOS do", button));
        return menu;
    }

    /// <summary>
    /// Makes one line ending's item.
    /// </summary>
    /// <param name="status">The status bar.</param>
    /// <param name="ending">The ending.</param>
    /// <param name="name">What the item says.</param>
    /// <param name="button">The button, whose window holds the icons.</param>
    /// <returns>The item.</returns>
    private static MenuItem Ending(StatusBarViewModel status, LineEnding ending, string name, Button button)
    {
        return new MenuItem
        {
            Header = Line(name, status.UniformLineEnding == ending, button),
            Command = status.ChooseLineEndingCommand,
            CommandParameter = ending,
        };
    }

    /// <summary>
    /// Makes the menu's first line, which says what a choice does and cannot be chosen.
    /// </summary>
    /// <param name="text">What it says.</param>
    /// <returns>The line.</returns>
    private static MenuItem Title(string text)
    {
        return new MenuItem { Header = new TextBlock { Text = text, Opacity = 0.7 }, IsEnabled = false };
    }

    /// <summary>
    /// Makes an item's line: its name, as text so an underscore is not an access key, and a check when it is the
    /// tab's own.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="chosen">Whether it is the tab's own.</param>
    /// <param name="button">The button, whose window holds the check icon.</param>
    /// <returns>The line.</returns>
    private static DockPanel Line(string name, bool chosen, Button button)
    {
        PathIcon check = new PathIcon
        {
            Data = button.FindResource("CheckIcon") as Geometry,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(24, 0, 0, 0),
            Opacity = chosen ? 1 : 0,
        };
        check.Classes.Add("icon");
        DockPanel.SetDock(check, Dock.Right);
        return new DockPanel { Children = { check, new TextBlock { Text = name } } };
    }

    #endregion Private Methods
}
