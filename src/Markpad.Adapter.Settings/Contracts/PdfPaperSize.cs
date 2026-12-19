namespace Markpad.Adapter.Settings.Contracts;

using System;

/// <summary>
/// The size of a custom paper for PDF export, in millimetres: the <c>pdfPaperSize</c> setting, which a
/// <c>pdfPaper</c> of <c>custom</c> uses (PRD EXP-4, docs/SDD.md section 12.39).
/// </summary>
public readonly record struct PdfPaperSize
{
    /// <summary>
    /// The shortest side accepted, in millimetres.
    /// </summary>
    public const double Smallest = 50;

    /// <summary>
    /// The longest side accepted, in millimetres.
    /// </summary>
    public const double Largest = 1200;

    /// <summary>
    /// The default, A4's size, which a custom paper starts from.
    /// </summary>
    public static readonly PdfPaperSize Default = new PdfPaperSize(210, 297);

    /// <summary>
    /// Initializes a new instance of the <see cref="PdfPaperSize"/> class.
    /// </summary>
    /// <param name="width">The width, from <see cref="Smallest"/> to <see cref="Largest"/> millimetres.</param>
    /// <param name="height">The height, from <see cref="Smallest"/> to <see cref="Largest"/> millimetres.</param>
    /// <exception cref="ArgumentOutOfRangeException">A side is outside that range, or not a number.</exception>
    public PdfPaperSize(double width, double height)
    {
        this.Width = Side(width);
        this.Height = Side(height);
    }

    /// <summary>
    /// Gets the width, in millimetres.
    /// </summary>
    public double Width { get; }

    /// <summary>
    /// Gets the height, in millimetres.
    /// </summary>
    public double Height { get; }

    /// <summary>
    /// Checks one side.
    /// </summary>
    /// <param name="millimetres">The side.</param>
    /// <returns>The side, once checked.</returns>
    private static double Side(double millimetres)
    {
        if (double.IsNaN(millimetres))
        {
            throw new ArgumentOutOfRangeException(nameof(millimetres), "A measure must be a number.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(millimetres, Smallest);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(millimetres, Largest);
        return millimetres;
    }
}
