namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the paper and margins <see cref="PdfPageSetup"/> gives each setting (PRD EXP-4).
/// </summary>
[TestClass]
public sealed class PdfPageSetupTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that each paper gives its PWG name and size, and that automatic paper follows the region.
    /// </summary>
    /// <param name="paper">The paper setting's name.</param>
    /// <param name="metric">Whether the region measures in metric.</param>
    /// <param name="name">The expected PWG name.</param>
    /// <param name="width">The expected width, in millimetres.</param>
    /// <param name="height">The expected height, in millimetres.</param>
    [TestMethod]
    [DataRow("Automatic", true, "iso_a4", 210, 297)]
    [DataRow("Automatic", false, "na_letter", 215.9, 279.4)]
    [DataRow("A4", false, "iso_a4", 210, 297)]
    [DataRow("Letter", true, "na_letter", 215.9, 279.4)]
    [DataRow("Legal", true, "na_legal", 215.9, 355.6)]
    [DataRow("A5", true, "iso_a5", 148, 210)]
    [DataRow("A3", true, "iso_a3", 297, 420)]
    [DataRow("B5", true, "iso_b5", 176, 250)]
    [DataRow("Tabloid", true, "na_ledger", 279.4, 431.8)]
    public void Of_Paper_GivesItsNameAndSize(string paper, bool metric, string name, double width, double height)
    {
        // Arrange (Given)
        AppSettings settings = Settings(System.Enum.Parse<PdfPaper>(paper), PdfMargins.Normal);

        // Act (When)
        PdfPageSetup page = PdfPageSetup.Of(settings, metric);

        // Assert (Then)
        Assert.AreEqual(
            new PdfPageSetup { PaperName = name, Width = width, Height = height, Margins = PdfMarginSides.Even(10) },
            page,
            $"{paper} paper should be {name}, {width} by {height} mm.");
    }

    /// <summary>
    /// Unit test to verify that each margins setting gives its width on every side.
    /// </summary>
    /// <param name="margins">The margins setting's name.</param>
    /// <param name="millimetres">The expected margin, in millimetres.</param>
    [TestMethod]
    [DataRow("Normal", 10)]
    [DataRow("Narrow", 6)]
    [DataRow("Wide", 25)]
    public void Of_Margins_GivesTheirWidth(string margins, double millimetres)
    {
        // Arrange (Given)
        AppSettings settings = Settings(PdfPaper.A4, System.Enum.Parse<PdfMargins>(margins));

        // Act (When)
        PdfPageSetup page = PdfPageSetup.Of(settings, metricRegion: true);

        // Assert (Then)
        Assert.AreEqual(PdfMarginSides.Even(millimetres), page.Margins, $"{margins} margins should be {millimetres}.");
    }

    /// <summary>
    /// Unit test to verify that a custom paper takes its size from <c>pdfPaperSize</c>, with no PWG name, and custom
    /// margins take each side from <c>pdfMarginSides</c>.
    /// </summary>
    [TestMethod]
    public void Of_Custom_GivesTheSizeAndEachSide()
    {
        // Arrange (Given)
        AppSettings settings = Settings(
            PdfPaper.Custom,
            PdfMargins.Custom,
            new PdfPaperSize(100, 160),
            new PdfMarginSides(20, 5, 15, 30));

        // Act (When)
        PdfPageSetup page = PdfPageSetup.Of(settings, metricRegion: true);

        // Assert (Then)
        Assert.AreEqual(
            new PdfPageSetup { Width = 100, Height = 160, Margins = new PdfMarginSides(20, 5, 15, 30) },
            page,
            "A custom paper and margins should be the sizes the settings give.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes the default settings with a paper and margins chosen.
    /// </summary>
    /// <param name="paper">The paper.</param>
    /// <param name="margins">The margins.</param>
    /// <param name="size">The custom paper's size, or <see langword="null"/> for the default.</param>
    /// <param name="sides">The custom margins, or <see langword="null"/> for the default.</param>
    /// <returns>The settings.</returns>
    private static AppSettings Settings(
        PdfPaper paper,
        PdfMargins margins,
        PdfPaperSize? size = null,
        PdfMarginSides? sides = null)
    {
        AppSettings defaults = AppSettings.Default;
        return new AppSettings
        {
            OpenMode = defaults.OpenMode,
            NewTabMode = defaults.NewTabMode,
            NewFileEncoding = defaults.NewFileEncoding,
            NewFileLineEnding = defaults.NewFileLineEnding,
            RestoreSession = defaults.RestoreSession,
            Theme = defaults.Theme,
            AllowRemoteImages = defaults.AllowRemoteImages,
            AttachmentFolder = defaults.AttachmentFolder,
            EditorFontFamily = defaults.EditorFontFamily,
            EditorFontSize = defaults.EditorFontSize,
            LineNumbers = defaults.LineNumbers,
            WordWrap = defaults.WordWrap,
            CheckSpelling = defaults.CheckSpelling,
            PreviewSizeThreshold = defaults.PreviewSizeThreshold,
            CheckForUpdates = defaults.CheckForUpdates,
            PdfPaper = paper,
            PdfMargins = margins,
            PdfPaperSize = size ?? defaults.PdfPaperSize,
            PdfMarginSides = sides ?? defaults.PdfMarginSides,
        };
    }

    #endregion Private Methods
}
