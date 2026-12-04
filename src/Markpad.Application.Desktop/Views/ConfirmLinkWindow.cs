namespace Markpad.Application.Desktop.Views;

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

/// <summary>
/// Shows a link's target before Markpad hands it to Windows, so the user sees exactly what will open (PRD NAV-3).
/// Closes with <see langword="true"/> when the user chooses Open.
/// </summary>
internal sealed class ConfirmLinkWindow : Window
{
    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="ConfirmLinkWindow"/> class.
    /// </summary>
    /// <param name="target">The address or path, as it will be opened.</param>
    public ConfirmLinkWindow(string target)
    {
        ArgumentNullException.ThrowIfNull(target);
        this.Title = "Open link";
        this.SizeToContent = SizeToContent.WidthAndHeight;
        this.MaxWidth = 560;
        this.CanResize = false;
        this.ShowInTaskbar = false;
        this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        this.Content = BuildContent(target, this.CreateButtons());
    }

    #endregion Constructors

    #region Private Methods

    /// <summary>
    /// Lays out the question, the target and the buttons.
    /// </summary>
    /// <param name="target">The address or path.</param>
    /// <param name="buttons">The Open and Cancel buttons.</param>
    /// <returns>The window's content.</returns>
    private static StackPanel BuildContent(string target, StackPanel buttons)
    {
        StackPanel content = new StackPanel { Margin = new Thickness(20), Spacing = 12 };
        content.Children.Add(new TextBlock { Text = "Open this outside Markpad?", FontWeight = FontWeight.SemiBold });
        content.Children.Add(new SelectableTextBlock { Text = target, TextWrapping = TextWrapping.Wrap });
        content.Children.Add(buttons);
        return content;
    }

    /// <summary>
    /// Creates the Open and Cancel buttons. Enter chooses Open; Escape chooses Cancel.
    /// </summary>
    /// <returns>The buttons, right-aligned.</returns>
    private StackPanel CreateButtons()
    {
        Button open = new Button { Content = "Open", IsDefault = true };
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        open.Click += (_, _) => this.Close(true);
        cancel.Click += (_, _) => this.Close(false);
        StackPanel buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
        };
        buttons.Children.Add(open);
        buttons.Children.Add(cancel);
        return buttons;
    }

    #endregion Private Methods
}
