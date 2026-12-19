namespace Markpad.Adapter.Settings.Contracts;

using System;

/// <summary>
/// The margin on each side of a PDF's pages, in millimetres: the <c>pdfMarginSides</c> setting, which a
/// <c>pdfMargins</c> of <c>custom</c> uses (PRD EXP-4, docs/SDD.md section 12.39).
/// </summary>
public readonly record struct PdfMarginSides
{
    /// <summary>
    /// The widest margin accepted, in millimetres, which leaves the smallest custom paper some room.
    /// </summary>
    public const double Widest = 50;

    /// <summary>
    /// The default, the normal margins' 10 mm on every side, which custom margins start from.
    /// </summary>
    public static readonly PdfMarginSides Default = new PdfMarginSides(10, 10, 10, 10);

    /// <summary>
    /// Initializes a new instance of the <see cref="PdfMarginSides"/> class.
    /// </summary>
    /// <param name="top">The top margin, from 0 to <see cref="Widest"/> millimetres.</param>
    /// <param name="right">The right margin, likewise.</param>
    /// <param name="bottom">The bottom margin, likewise.</param>
    /// <param name="left">The left margin, likewise.</param>
    /// <exception cref="ArgumentOutOfRangeException">A margin is outside that range, or not a number.</exception>
    public PdfMarginSides(double top, double right, double bottom, double left)
    {
        this.Top = Margin(top);
        this.Right = Margin(right);
        this.Bottom = Margin(bottom);
        this.Left = Margin(left);
    }

    /// <summary>
    /// Gets the top margin, in millimetres.
    /// </summary>
    public double Top { get; }

    /// <summary>
    /// Gets the right margin, in millimetres.
    /// </summary>
    public double Right { get; }

    /// <summary>
    /// Gets the bottom margin, in millimetres.
    /// </summary>
    public double Bottom { get; }

    /// <summary>
    /// Gets the left margin, in millimetres.
    /// </summary>
    public double Left { get; }

    /// <summary>
    /// Gets the same margin on every side.
    /// </summary>
    /// <param name="millimetres">The margin.</param>
    /// <returns>The margins.</returns>
    public static PdfMarginSides Even(double millimetres)
    {
        return new PdfMarginSides(millimetres, millimetres, millimetres, millimetres);
    }

    /// <summary>
    /// Checks one margin.
    /// </summary>
    /// <param name="millimetres">The margin.</param>
    /// <returns>The margin, once checked.</returns>
    private static double Margin(double millimetres)
    {
        if (double.IsNaN(millimetres))
        {
            throw new ArgumentOutOfRangeException(nameof(millimetres), "A measure must be a number.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(millimetres, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(millimetres, Widest);
        return millimetres;
    }
}
