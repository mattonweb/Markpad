namespace Markpad.Adapter.Settings.Contracts;

using System;

/// <summary>
/// How large the document is drawn, as a percentage of its normal size (PRD PLAIN-4, NAV-4).
/// </summary>
public readonly record struct ZoomLevel
{
    /// <summary>
    /// The smallest level kept.
    /// </summary>
    public const int Smallest = 50;

    /// <summary>
    /// The largest level kept.
    /// </summary>
    public const int Largest = 300;

    /// <summary>
    /// The normal size, of a first run.
    /// </summary>
    public static readonly ZoomLevel Default = new ZoomLevel(100);

    /// <summary>
    /// Initializes a new instance of the <see cref="ZoomLevel"/> class.
    /// </summary>
    /// <param name="percent">The level, from <see cref="Smallest"/> to <see cref="Largest"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The level is outside that range.</exception>
    public ZoomLevel(int percent)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(percent, Smallest);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(percent, Largest);
        this.Percent = percent;
    }

    /// <summary>
    /// Gets the level as a percentage: 100 is the normal size.
    /// </summary>
    public int Percent { get; }
}
