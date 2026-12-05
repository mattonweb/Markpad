namespace Markpad.Application.Desktop.Views;

using Avalonia.Controls;

/// <summary>
/// The start screen, shown while no tab is open: Open file, New file, and the recent files (PRD OPEN-5). It has no
/// code of its own; its markup binds to the window's view model. Avalonia's XAML source generator requires the
/// partial class.
/// </summary>
internal sealed partial class StartView : UserControl
{
    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="StartView"/> class.
    /// </summary>
    public StartView()
    {
        this.InitializeComponent();
    }

    #endregion Constructors
}
