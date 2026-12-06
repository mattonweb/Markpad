namespace Markpad.Application.Desktop.Views;

using Avalonia.Controls;
using Markpad.Application.Desktop.ViewModels;

/// <summary>
/// The settings window (PRD UI-2). Its markup binds to a <see cref="SettingsViewModel"/>; it closes with the user's
/// <see cref="SettingsChoice"/>. Avalonia's XAML source generator requires the partial class.
/// </summary>
internal sealed partial class SettingsWindow : Window
{
    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsWindow"/> class.
    /// </summary>
    public SettingsWindow()
    {
        this.InitializeComponent();
        this.SaveButton.Click += (_, _) => this.Close(SettingsChoice.Save);
        this.CancelButton.Click += (_, _) => this.Close(SettingsChoice.Cancel);
        this.EditFileButton.Click += (_, _) => this.Close(SettingsChoice.EditFile);
    }

    #endregion Constructors
}
