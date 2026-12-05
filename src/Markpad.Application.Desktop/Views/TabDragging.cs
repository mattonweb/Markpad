namespace Markpad.Application.Desktop.Views;

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Markpad.Application.Desktop.ViewModels;

/// <summary>
/// Lets the user drag a tab along the tab strip to put it somewhere else. Once the pointer has moved a few pixels with
/// the button down, the tab follows it: its place is the number of other tabs whose middle is left of the pointer, so
/// tabs of different widths do not swap back and forth. A press on a tab's own buttons starts no drag.
/// </summary>
internal sealed class TabDragging
{
    /// <summary>
    /// How far, in pixels, the pointer moves before a press becomes a drag, so a click still only selects.
    /// </summary>
    private const double Threshold = 4;

    /// <summary>
    /// The tab strip.
    /// </summary>
    private readonly ListBox _tabs;

    /// <summary>
    /// The tab pressed and where, or <see langword="null"/> when the button is up.
    /// </summary>
    private (TabViewModel Tab, Point Start)? _press;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TabDragging"/> class, and starts listening to the tab strip.
    /// </summary>
    /// <param name="tabs">The tab strip, whose data context is the window's view model.</param>
    private TabDragging(ListBox tabs)
    {
        this._tabs = tabs;
        const RoutingStrategies Tunnel = RoutingStrategies.Tunnel;
        tabs.AddHandler(InputElement.PointerPressedEvent, this.OnPressed, Tunnel, handledEventsToo: true);
        tabs.AddHandler(InputElement.PointerMovedEvent, this.OnMoved, Tunnel, handledEventsToo: true);
        tabs.AddHandler(InputElement.PointerReleasedEvent, this.OnReleased, Tunnel, handledEventsToo: true);
        tabs.AddHandler(InputElement.PointerCaptureLostEvent, this.OnCaptureLost, RoutingStrategies.Direct);
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Lets the user drag the tabs of a tab strip. The tab strip's handlers keep the dragging alive as long as it is.
    /// </summary>
    /// <param name="tabs">The tab strip, whose data context is the window's view model.</param>
    public static void Attach(ListBox tabs)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        _ = new TabDragging(tabs);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Tells whether a press landed on a button, such as a tab's menu or close button.
    /// </summary>
    /// <param name="source">What the press landed on.</param>
    /// <returns>Whether it is a button or inside one.</returns>
    private static bool IsOnButton(object? source)
    {
        return source is Visual visual && visual.FindAncestorOfType<Button>(includeSelf: true) is not null;
    }

    /// <summary>
    /// Remembers which tab the left button went down on, and where.
    /// </summary>
    /// <param name="sender">The tab strip.</param>
    /// <param name="e">The press.</param>
    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(this._tabs);
        bool starts = point.Properties.IsLeftButtonPressed && !IsOnButton(e.Source);
        this._press = starts && (e.Source as StyledElement)?.DataContext is TabViewModel tab
            ? (tab, point.Position)
            : null;
    }

    /// <summary>
    /// Starts the drag once the pointer has moved far enough, then moves the tab to where the pointer is.
    /// </summary>
    /// <param name="sender">The tab strip.</param>
    /// <param name="e">The move.</param>
    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (this._press is not { } press || this._tabs.DataContext is not MainWindowViewModel window)
        {
            return;
        }

        Point position = e.GetPosition(this._tabs);
        if (e.Pointer.Captured != this._tabs && !this.TryStart(e.Pointer, press.Start, position))
        {
            return;
        }

        window.TabStrip.Move(press.Tab, this.PlaceAt(press.Tab, position.X));
    }

    /// <summary>
    /// Ends the press, and the drag if there was one, so the release does nothing else.
    /// </summary>
    /// <param name="sender">The tab strip.</param>
    /// <param name="e">The release.</param>
    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        this._press = null;
        if (e.Pointer.Captured == this._tabs)
        {
            e.Pointer.Capture(null);
            e.Handled = true;
        }
    }

    /// <summary>
    /// Forgets the press when the tab strip loses the pointer, as when another window takes it.
    /// </summary>
    /// <param name="sender">The tab strip.</param>
    /// <param name="e">The loss.</param>
    private void OnCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        this._press = null;
    }

    /// <summary>
    /// Starts a drag, taking the pointer, when it has moved far enough from where it was pressed.
    /// </summary>
    /// <param name="pointer">The pointer.</param>
    /// <param name="start">Where it was pressed.</param>
    /// <param name="position">Where it is.</param>
    /// <returns>Whether the drag started.</returns>
    private bool TryStart(IPointer pointer, Point start, Point position)
    {
        if (Math.Abs(position.X - start.X) < Threshold)
        {
            return false;
        }

        pointer.Capture(this._tabs);
        return true;
    }

    /// <summary>
    /// Works out where a dragged tab belongs: after every other tab whose middle is left of the pointer.
    /// </summary>
    /// <param name="dragged">The dragged tab.</param>
    /// <param name="x">The pointer's distance from the tab strip's left edge.</param>
    /// <returns>The tab's place.</returns>
    private int PlaceAt(TabViewModel dragged, double x)
    {
        return this._tabs.GetRealizedContainers()
            .Where(container => container.DataContext != dragged)
            .Count(container => this.MiddleOf(container) < x);
    }

    /// <summary>
    /// Finds the middle of a tab, from the tab strip's left edge.
    /// </summary>
    /// <param name="container">The tab's container.</param>
    /// <returns>The distance.</returns>
    private double MiddleOf(Control container)
    {
        Point? middle = container.TranslatePoint(new Point(container.Bounds.Width / 2, 0), this._tabs);
        return middle?.X ?? double.MaxValue;
    }

    #endregion Private Methods
}
