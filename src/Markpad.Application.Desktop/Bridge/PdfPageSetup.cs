namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// The paper and margins a PDF export is laid out with (PRD EXP-4), from the <c>pdfPaper</c> and <c>pdfMargins</c>
/// settings, in the units both engines take: millimetres, and the paper's PWG name for GTK.
/// </summary>
internal sealed record PdfPageSetup
{
    /// <summary>
    /// Gets the paper's PWG name, such as <c>iso_a4</c>, which GTK looks the paper up by.
    /// </summary>
    required public string PaperName { get; init; }

    /// <summary>
    /// Gets the paper's width, in millimetres.
    /// </summary>
    required public double Width { get; init; }

    /// <summary>
    /// Gets the paper's height, in millimetres.
    /// </summary>
    required public double Height { get; init; }

    /// <summary>
    /// Gets the margin on every side, in millimetres.
    /// </summary>
    required public double Margin { get; init; }

    /// <summary>
    /// Gets the page setup the settings name.
    /// </summary>
    /// <param name="paper">The paper setting.</param>
    /// <param name="margins">The margins setting.</param>
    /// <param name="metricRegion">Whether the region measures in metric, which makes automatic paper A4.</param>
    /// <returns>The page setup.</returns>
    public static PdfPageSetup Of(PdfPaper paper, PdfMargins margins, bool metricRegion)
    {
        double margin = margins switch
        {
            PdfMargins.Narrow => 6,
            PdfMargins.Wide => 25,
            _ => 10,
        };
        PdfPaper regional = metricRegion ? PdfPaper.A4 : PdfPaper.Letter;
        PdfPageSetup sheet = (paper == PdfPaper.Automatic ? regional : paper) switch
        {
            PdfPaper.Letter => Sheet("na_letter", 215.9, 279.4),
            PdfPaper.Legal => Sheet("na_legal", 215.9, 355.6),
            PdfPaper.A5 => Sheet("iso_a5", 148, 210),
            _ => Sheet("iso_a4", 210, 297),
        };
        return sheet with { Margin = margin };
    }

    /// <summary>
    /// Makes a paper's setup, with no margin.
    /// </summary>
    /// <param name="name">The paper's PWG name.</param>
    /// <param name="width">Its width, in millimetres.</param>
    /// <param name="height">Its height, in millimetres.</param>
    /// <returns>The page setup.</returns>
    private static PdfPageSetup Sheet(string name, double width, double height)
    {
        return new PdfPageSetup { PaperName = name, Width = width, Height = height, Margin = 0 };
    }
}
