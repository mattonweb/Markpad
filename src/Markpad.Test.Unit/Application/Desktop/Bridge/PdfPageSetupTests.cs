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
    public void Of_Paper_GivesItsNameAndSize(string paper, bool metric, string name, double width, double height)
    {
        // Arrange (Given)
        PdfPaper chosen = System.Enum.Parse<PdfPaper>(paper);

        // Act (When)
        PdfPageSetup page = PdfPageSetup.Of(chosen, PdfMargins.Normal, metric);

        // Assert (Then)
        Assert.AreEqual(
            new PdfPageSetup { PaperName = name, Width = width, Height = height, Margin = 10 },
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
        PdfMargins chosen = System.Enum.Parse<PdfMargins>(margins);

        // Act (When)
        PdfPageSetup page = PdfPageSetup.Of(PdfPaper.A4, chosen, metricRegion: true);

        // Assert (Then)
        Assert.AreEqual(millimetres, page.Margin, $"{margins} margins should be {millimetres} mm.");
    }

    #endregion Public Methods
}
