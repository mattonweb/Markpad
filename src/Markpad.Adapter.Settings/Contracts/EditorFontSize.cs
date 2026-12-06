namespace Markpad.Adapter.Settings.Contracts;

using System;

/// <summary>
/// The editor's font size in Source and plain-text modes, in pixels: the <c>editorFontSize</c> setting (PRD UI-4).
/// </summary>
public readonly record struct EditorFontSize
{
    /// <summary>
    /// The smallest size accepted.
    /// </summary>
    public const int Smallest = 8;

    /// <summary>
    /// The largest size accepted.
    /// </summary>
    public const int Largest = 48;

    /// <summary>
    /// The default, the page's own size.
    /// </summary>
    public static readonly EditorFontSize Default = new EditorFontSize(14);

    /// <summary>
    /// Initializes a new instance of the <see cref="EditorFontSize"/> class.
    /// </summary>
    /// <param name="pixels">The size, from <see cref="Smallest"/> to <see cref="Largest"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The size is outside that range.</exception>
    public EditorFontSize(int pixels)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pixels, Smallest);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pixels, Largest);
        this.Pixels = pixels;
    }

    /// <summary>
    /// Gets the size in pixels.
    /// </summary>
    public int Pixels { get; }
}
