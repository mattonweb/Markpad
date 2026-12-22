namespace Markpad.Application.Desktop.Views;

using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.ViewModels;

/// <summary>
/// Makes the status bar's encoding and line-endings menus each time one opens, with a check on the selected tab's
/// own (PRD EDIT-10). A choice changes what the next save writes, never the text, but for those under Reopen with
/// encoding, which read the file again (PRD EDIT-16). The menus are made here, as the tab list's is, because a menu
/// flyout takes either its own items or a bound list, not both.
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
    /// Makes the encoding menu: every encoding the tab can be saved in, then those its file can be read in again.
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
            MenuItem item = Item(option.Name, option.Matches(status.Format), button);
            item.Command = status.ChooseEncodingCommand;
            item.CommandParameter = option;
            menu.Items.Add(item);
        }

        menu.Items.Add(new Separator());
        menu.Items.Add(ReopenMenu(status, button));
        return menu;
    }

    /// <summary>
    /// Makes the encoding menu's last item, whose own menu lists the encodings the tab's file can be read in again. A
    /// tab with no file has nothing to read.
    /// </summary>
    /// <param name="status">The status bar.</param>
    /// <param name="button">The button, whose window holds the icons.</param>
    /// <returns>The item.</returns>
    private static MenuItem ReopenMenu(StatusBarViewModel status, Button button)
    {
        const string name = "Reopen with encoding";
        MenuItem reopen = new MenuItem
        {
            Header = new TextBlock { Text = name },
            IsEnabled = status.FileEncoding is not null,
        };
        AutomationProperties.SetName(reopen, name);
        foreach (EncodingOption option in status.ReopenOptions())
        {
            MenuItem item = Item(option.Name, option.Encoding == status.FileEncoding, button);
            item.Command = status.ReopenCommand;
            item.CommandParameter = option;
            reopen.Items.Add(item);
        }

        return reopen;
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
        MenuItem item = Item(name, status.UniformLineEnding == ending, button);
        item.Command = status.ChooseLineEndingCommand;
        item.CommandParameter = ending;
        return item;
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
    /// Makes an item with its name and check, and tells a screen reader the name, which it cannot take from a line.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="chosen">Whether it is the tab's own.</param>
    /// <param name="button">The button, whose window holds the check icon.</param>
    /// <returns>The item, with no command yet.</returns>
    private static MenuItem Item(string name, bool chosen, Button button)
    {
        MenuItem item = new MenuItem { Header = Line(name, chosen, button) };
        AutomationProperties.SetName(item, name);
        return item;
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
