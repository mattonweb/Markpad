namespace Markpad.Application.Desktop.Views;

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Markpad.Application.Desktop.ViewModels;

/// <summary>
/// Makes the tab list's menu each time it opens: Close all, then every open tab in tab-strip order, with a check on
/// the selected one, as Obsidian's tab list has. A menu flyout takes either its own items or a bound list, not
/// both, so the items are made here rather than in the markup.
/// </summary>
internal static class TabListMenu
{
    #region Public Methods

    /// <summary>
    /// Shows the tab list's menu below a button each time it is clicked, made afresh from the open tabs.
    /// </summary>
    /// <param name="button">The button, whose data context is the window's view model.</param>
    public static void Attach(Button button)
    {
        ArgumentNullException.ThrowIfNull(button);
        button.Click += (_, _) =>
        {
            if (button.DataContext is MainWindowViewModel window)
            {
                Build(window.TabList, button).ShowAt(button);
            }
        };
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes the menu: Close all, then the open tabs.
    /// </summary>
    /// <param name="list">The tab list.</param>
    /// <param name="button">The button, whose window holds the icons.</param>
    /// <returns>The menu.</returns>
    private static MenuFlyout Build(TabListViewModel list, Button button)
    {
        MenuFlyout menu = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedRight };
        menu.Items.Add(new MenuItem
        {
            Header = "Close _all",
            Icon = Icon(button, "CloseIcon"),
            Command = list.CloseAllCommand,
        });
        menu.Items.Add(new Separator());
        foreach (TabViewModel tab in list.Tabs)
        {
            MenuItem item = new MenuItem
            {
                Header = Header(tab, tab == list.SelectedTab, button),
                Icon = Icon(button, "DocumentIcon"),
                Command = list.SelectTabCommand,
                CommandParameter = tab,
            };
            ToolTip.SetTip(item, tab.ToolTip);
            menu.Items.Add(item);
        }

        return menu;
    }

    /// <summary>
    /// Makes a tab's line in the menu: its name, a dot when it has unsaved changes, and a check when it is selected.
    /// The name is shown as text, so an underscore in it is not taken for an access key.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="selected">Whether it is the selected tab.</param>
    /// <param name="button">The button, whose window holds the icons.</param>
    /// <returns>The line.</returns>
    private static DockPanel Header(TabViewModel tab, bool selected, Button button)
    {
        PathIcon check = Icon(button, "CheckIcon");
        check.Margin = new Thickness(24, 0, 0, 0);
        check.Opacity = selected ? 1 : 0;
        DockPanel.SetDock(check, Dock.Right);
        string name = tab.Modified ? tab.Name + " ●" : tab.Name;
        TextBlock text = new TextBlock { Text = name, MaxWidth = 320, TextTrimming = TextTrimming.CharacterEllipsis };
        return new DockPanel { Children = { check, text } };
    }

    /// <summary>
    /// Makes one of the window's icons (Assets/Toolbar/WindowIcons.axaml), drawn as the icon class draws it.
    /// </summary>
    /// <param name="button">The button, whose window holds the icons.</param>
    /// <param name="key">The icon's key.</param>
    /// <returns>The icon.</returns>
    private static PathIcon Icon(Button button, string key)
    {
        PathIcon icon = new PathIcon
        {
            Data = button.FindResource(key) as Geometry,
            VerticalAlignment = VerticalAlignment.Center,
        };
        icon.Classes.Add("icon");
        return icon;
    }

    #endregion Private Methods
}
