namespace Markpad.Adapter.Settings.Contracts;

using System;

/// <summary>
/// The outline pane's width, in device-independent pixels, as the splitter left it.
/// </summary>
public readonly record struct OutlineWidth
{
    /// <summary>
    /// The narrowest width kept; a narrower one, which the splitter can make, comes back as this.
    /// </summary>
    public const double Narrowest = 120;

    /// <summary>
    /// The widest width kept.
    /// </summary>
    public const double Widest = 1200;

    /// <summary>
    /// The width of a first run.
    /// </summary>
    public static readonly OutlineWidth Default = new OutlineWidth(240);

    /// <summary>
    /// Initializes a new instance of the <see cref="OutlineWidth"/> class.
    /// </summary>
    /// <param name="pixels">The width, from <see cref="Narrowest"/> to <see cref="Widest"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The width is outside that range, or not a number.</exception>
    public OutlineWidth(double pixels)
    {
        if (!double.IsFinite(pixels))
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "The width must be a number.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(pixels, Narrowest);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pixels, Widest);
        this.Pixels = pixels;
    }

    /// <summary>
    /// Gets the width in device-independent pixels.
    /// </summary>
    public double Pixels { get; }
}
