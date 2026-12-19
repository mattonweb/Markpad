namespace Markpad.Application.Desktop.Bridge;

using System;
using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// The paper and margins a PDF export is laid out with (PRD EXP-4), from the <c>pdfPaper</c>, <c>pdfMargins</c>,
/// <c>pdfPaperSize</c> and <c>pdfMarginSides</c> settings, in the units both engines take: millimetres, and the
/// paper's PWG name for GTK.
/// </summary>
internal sealed record PdfPageSetup
{
    /// <summary>
    /// Gets the paper's PWG name, such as <c>iso_a4</c>, which GTK looks the paper up by; <see langword="null"/> for a
    /// custom paper, which GTK is given by its size.
    /// </summary>
    public string? PaperName { get; init; }

    /// <summary>
    /// Gets the paper's width, in millimetres.
    /// </summary>
    required public double Width { get; init; }

    /// <summary>
    /// Gets the paper's height, in millimetres.
    /// </summary>
    required public double Height { get; init; }

    /// <summary>
    /// Gets the margin on each side, in millimetres.
    /// </summary>
    required public PdfMarginSides Margins { get; init; }

    /// <summary>
    /// Gets the page setup the settings name.
    /// </summary>
    /// <param name="settings">The settings in effect.</param>
    /// <param name="metricRegion">Whether the region measures in metric, which makes automatic paper A4.</param>
    /// <returns>The page setup.</returns>
    public static PdfPageSetup Of(AppSettings settings, bool metricRegion)
    {
        ArgumentNullException.ThrowIfNull(settings);
        PdfMarginSides margins = settings.PdfMargins switch
        {
            PdfMargins.Narrow => PdfMarginSides.Even(6),
            PdfMargins.Wide => PdfMarginSides.Even(25),
            PdfMargins.Custom => settings.PdfMarginSides,
            _ => PdfMarginSides.Even(10),
        };
        PdfPaper regional = metricRegion ? PdfPaper.A4 : PdfPaper.Letter;
        PdfPageSetup sheet = (settings.PdfPaper == PdfPaper.Automatic ? regional : settings.PdfPaper) switch
        {
            PdfPaper.Letter => Sheet("na_letter", 215.9, 279.4),
            PdfPaper.Legal => Sheet("na_legal", 215.9, 355.6),
            PdfPaper.A5 => Sheet("iso_a5", 148, 210),
            PdfPaper.A3 => Sheet("iso_a3", 297, 420),
            PdfPaper.B5 => Sheet("iso_b5", 176, 250),
            PdfPaper.Tabloid => Sheet("na_ledger", 279.4, 431.8),
            PdfPaper.Custom => Sheet(null, settings.PdfPaperSize.Width, settings.PdfPaperSize.Height),
            _ => Sheet("iso_a4", 210, 297),
        };
        return sheet with { Margins = margins };
    }

    /// <summary>
    /// Makes a paper's setup, with no margins.
    /// </summary>
    /// <param name="name">The paper's PWG name, or <see langword="null"/> for a custom paper.</param>
    /// <param name="width">Its width, in millimetres.</param>
    /// <param name="height">Its height, in millimetres.</param>
    /// <returns>The page setup.</returns>
    private static PdfPageSetup Sheet(string? name, double width, double height)
    {
        return new PdfPageSetup { PaperName = name, Width = width, Height = height, Margins = PdfMarginSides.Even(0) };
    }
}
