namespace Markpad.Adapter.Settings.Contracts;

/// <summary>
/// The paper a PDF export is laid out on: the <c>pdfPaper</c> setting (PRD EXP-4).
/// </summary>
public enum PdfPaper
{
    /// <summary>
    /// A4 where the region measures in metric and Letter elsewhere, written <c>automatic</c>: the default.
    /// </summary>
    Automatic,

    /// <summary>
    /// A4, 210 by 297 mm, written <c>a4</c>.
    /// </summary>
    A4,

    /// <summary>
    /// US Letter, 8.5 by 11 inches, written <c>letter</c>.
    /// </summary>
    Letter,

    /// <summary>
    /// US Legal, 8.5 by 14 inches, written <c>legal</c>.
    /// </summary>
    Legal,

    /// <summary>
    /// A5, 148 by 210 mm, written <c>a5</c>.
    /// </summary>
    A5,

    /// <summary>
    /// A3, 297 by 420 mm, written <c>a3</c>.
    /// </summary>
    A3,

    /// <summary>
    /// ISO B5, 176 by 250 mm, written <c>b5</c>.
    /// </summary>
    B5,

    /// <summary>
    /// US Tabloid, 11 by 17 inches, written <c>tabloid</c>.
    /// </summary>
    Tabloid,

    /// <summary>
    /// The size the <c>pdfPaperSize</c> setting gives, written <c>custom</c>.
    /// </summary>
    Custom,
}
