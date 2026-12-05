namespace Markpad.Application.Desktop.Views;

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Markpad.Application.Desktop.ViewModels;

/// <summary>
/// Asks whether to save a tab's changes before closing it: the only prompt about unsaved work (PRD SESS-4). Closes
/// with the user's <see cref="SaveChoice"/>.
/// </summary>
internal sealed class SaveChangesWindow : Window
{
    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="SaveChangesWindow"/> class.
    /// </summary>
    /// <param name="name">The tab's name, as its tab shows it.</param>
    public SaveChangesWindow(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        this.Title = "Markpad";
        this.SizeToContent = SizeToContent.WidthAndHeight;
        this.MaxWidth = 560;
        this.CanResize = false;
        this.ShowInTaskbar = false;
        this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        StackPanel content = new StackPanel { Margin = new Thickness(20), Spacing = 12 };
        content.Children.Add(new TextBlock
        {
            Text = $"Save changes to {name}?",
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap,
        });
        content.Children.Add(this.CreateButtons());
        this.Content = content;
    }

    #endregion Constructors

    #region Private Methods

    /// <summary>
    /// Creates the Save, Don't Save and Cancel buttons. Enter chooses Save; Escape chooses Cancel.
    /// </summary>
    /// <returns>The buttons, right-aligned.</returns>
    private StackPanel CreateButtons()
    {
        Button save = new Button { Content = "_Save", IsDefault = true };
        Button discard = new Button { Content = "Do_n't Save" };
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        save.Click += (_, _) => this.Close(SaveChoice.Save);
        discard.Click += (_, _) => this.Close(SaveChoice.DontSave);
        cancel.Click += (_, _) => this.Close(SaveChoice.Cancel);
        StackPanel buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
        };
        buttons.Children.Add(save);
        buttons.Children.Add(discard);
        buttons.Children.Add(cancel);
        return buttons;
    }

    #endregion Private Methods
}
