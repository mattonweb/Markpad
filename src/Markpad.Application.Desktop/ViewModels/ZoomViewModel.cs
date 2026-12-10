namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// The document's zoom (PRD PLAIN-4, NAV-4): one level for every tab and mode, changed by Ctrl+plus and Ctrl+minus,
/// Ctrl and the mouse wheel, or the window menu, and kept for the next start.
/// </summary>
internal sealed partial class ZoomViewModel : ObservableObject
{
    /// <summary>
    /// The levels zooming in and out steps through, as a browser's are.
    /// </summary>
    private static readonly ImmutableArray<int> Steps = [50, 67, 75, 80, 90, 100, 110, 125, 150, 175, 200, 250, 300];

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="ZoomViewModel"/> class, at the normal size.
    /// </summary>
    public ZoomViewModel()
    {
        this.Level = ZoomLevel.Default;
    }

    #endregion Constructors

    #region Events

    /// <summary>
    /// Raised when the user changes the level, so it can be shown and kept.
    /// </summary>
    public event EventHandler? Changed;

    #endregion Events

    #region Properties

    /// <summary>
    /// Gets the level.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    [NotifyPropertyChangedFor(nameof(IsZoomed))]
    [NotifyCanExecuteChangedFor(nameof(ZoomInCommand))]
    [NotifyCanExecuteChangedFor(nameof(ZoomOutCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResetZoomCommand))]
    public partial ZoomLevel Level { get; private set; }

    /// <summary>
    /// Gets the level as the status bar shows it, such as <c>125%</c>.
    /// </summary>
    public string Label => string.Create(CultureInfo.CurrentCulture, $"{this.Level.Percent}%");

    /// <summary>
    /// Gets a value indicating whether the document is drawn at other than its normal size, when the status bar shows
    /// the level.
    /// </summary>
    public bool IsZoomed => this.Level != ZoomLevel.Default;

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Sets the level kept from the last run, without raising <see cref="Changed"/>.
    /// </summary>
    /// <param name="level">The level.</param>
    public void Restore(ZoomLevel level)
    {
        this.Level = level;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Draws the document one step larger.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanZoomIn))]
    private void ZoomIn()
    {
        int percent = this.Level.Percent;
        this.Change(Steps.First(step => step > percent));
    }

    /// <summary>
    /// Draws the document one step smaller.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanZoomOut))]
    private void ZoomOut()
    {
        int percent = this.Level.Percent;
        this.Change(Steps.Last(step => step < percent));
    }

    /// <summary>
    /// Draws the document at its normal size again.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsZoomed))]
    private void ResetZoom()
    {
        this.Change(ZoomLevel.Default.Percent);
    }

    /// <summary>
    /// Gets whether the document can be drawn larger.
    /// </summary>
    /// <returns><see langword="true"/> below the largest level.</returns>
    private bool CanZoomIn()
    {
        return this.Level.Percent < ZoomLevel.Largest;
    }

    /// <summary>
    /// Gets whether the document can be drawn smaller.
    /// </summary>
    /// <returns><see langword="true"/> above the smallest level.</returns>
    private bool CanZoomOut()
    {
        return this.Level.Percent > ZoomLevel.Smallest;
    }

    /// <summary>
    /// Sets the level the user chose and reports it.
    /// </summary>
    /// <param name="percent">The level, as a percentage.</param>
    private void Change(int percent)
    {
        this.Level = new ZoomLevel(percent);
        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    #endregion Private Methods
}
