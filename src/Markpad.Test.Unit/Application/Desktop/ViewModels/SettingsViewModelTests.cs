namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="SettingsViewModel"/> edits the common settings and builds the
/// settings to save (PRD UI-2).
/// </summary>
[TestClass]
public sealed class SettingsViewModelTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that the window opens with the settings in effect, and builds them back unchanged.
    /// </summary>
    [TestMethod]
    public void Build_Unchanged_GivesTheSameSettings()
    {
        // Arrange (Given)
        SettingsViewModel editor = new SettingsViewModel(AppSettings.Default);

        // Act (When)
        AppSettings? built = editor.Build();

        // Assert (Then)
        Assert.AreEqual(
            AppSettings.Default,
            built,
            "Saving without a change should give the same settings.");
    }

    /// <summary>
    /// Unit test to verify that the choices made in the window are the settings it builds.
    /// </summary>
    [TestMethod]
    public void Build_Changed_GivesTheChoices()
    {
        // Arrange (Given)
        SettingsViewModel editor = new SettingsViewModel(AppSettings.Default)
        {
            ThemeIndex = 2,
            OpenModeIndex = 1,
            NewTabIndex = 1,
            NewFileEncodingIndex = 2,
            NewFileLineEndingIndex = 1,
            FontSize = 18,
            AttachmentFolder = "media/pasted",
            PdfPaperIndex = 3,
            PdfMarginsIndex = 2,
        };

        // Act (When)
        AppSettings? built = editor.Build();

        // Assert (Then)
        Assert.IsNotNull(
            built,
            "The choices should be saved.");
        Assert.AreEqual(
            ThemeChoice.Dark,
            built.Theme,
            "The third theme should be dark.");
        Assert.AreEqual(
            OpenMode.Read,
            built.OpenMode,
            "The second mode should be Read.");
        Assert.AreEqual(
            NewTabMode.Plain,
            built.NewTabMode,
            "The second choice should be plain text.");
        Assert.AreEqual(
            NewFileEncoding.Utf16LittleEndian,
            built.NewFileEncoding,
            "The third encoding should be UTF-16 LE.");
        Assert.AreEqual(
            NewFileLineEnding.LineFeed,
            built.NewFileLineEnding,
            "The second line ending should be LF.");
        Assert.AreEqual(
            18,
            built.EditorFontSize.Pixels,
            "The font size should be 18.");
        Assert.AreEqual(
            new AttachmentFolderName("media/pasted"),
            built.AttachmentFolder,
            "The images folder should be the one typed.");
        Assert.AreEqual(
            PdfPaper.Legal,
            built.PdfPaper,
            "The fourth paper should be Legal.");
        Assert.AreEqual(
            PdfMargins.Wide,
            built.PdfMargins,
            "The third margins should be wide.");
    }

    /// <summary>
    /// Unit test to verify that a custom paper and custom margins build from their number boxes.
    /// </summary>
    [TestMethod]
    public void Build_CustomPdf_GivesTheBoxes()
    {
        // Arrange (Given)
        SettingsViewModel editor = new SettingsViewModel(AppSettings.Default)
        {
            PdfPaperIndex = (int)PdfPaper.Custom,
            PdfMarginsIndex = (int)PdfMargins.Custom,
            PaperWidth = 100,
            PaperHeight = 150.5m,
            MarginTop = 12,
            MarginRight = 0,
            MarginBottom = 18,
            MarginLeft = 25,
        };

        // Act (When)
        AppSettings? built = editor.Build();

        // Assert (Then)
        Assert.IsTrue(editor.IsCustomPaper && editor.IsCustomMargins, "The window should show the boxes.");
        Assert.AreEqual(new PdfPaperSize(100, 150.5), built?.PdfPaperSize, "The size should be the boxes'.");
        Assert.AreEqual(new PdfMarginSides(12, 0, 18, 25), built?.PdfMarginSides, "The margins should be the boxes'.");
    }

    /// <summary>
    /// Unit test to verify that a custom paper or margin box that is empty or out of range cannot be saved, while the
    /// same boxes are ignored when their choice is not custom.
    /// </summary>
    /// <param name="custom">Whether the paper and margins are custom.</param>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Build_CustomPdfOutOfRange_IsRefusedOnlyWhenCustom(bool custom)
    {
        // Arrange (Given)
        SettingsViewModel editor = new SettingsViewModel(AppSettings.Default)
        {
            PdfPaperIndex = custom ? (int)PdfPaper.Custom : (int)PdfPaper.A4,
            PaperWidth = 20,
            MarginLeft = null,
        };

        // Act (When)
        AppSettings? built = editor.Build();

        // Assert (Then)
        Assert.AreEqual(!custom, editor.CanSave, "Only a custom paper should be checked.");
        Assert.AreEqual(!custom, built is not null, "The settings should be built only when they can be saved.");
        Assert.AreEqual(custom, editor.Problem.Contains("width and height", System.StringComparison.Ordinal));
    }

    /// <summary>
    /// Unit test to verify that an images folder outside the document's folder cannot be saved, and the window says
    /// why.
    /// </summary>
    [TestMethod]
    public void Build_FolderLeavesTheDocument_IsRefused()
    {
        // Arrange (Given)
        SettingsViewModel editor = new SettingsViewModel(AppSettings.Default) { AttachmentFolder = "../elsewhere" };

        // Act (When)
        AppSettings? built = editor.Build();

        // Assert (Then)
        Assert.IsNull(
            built,
            "A folder outside the document's should not be saved.");
        Assert.IsFalse(
            editor.CanSave,
            "Save should be unavailable.");
        StringAssert.Contains(
            editor.Problem,
            "images folder",
            "The window should say what is wrong.");
    }

    /// <summary>
    /// Unit test to verify that an empty font size box cannot be saved.
    /// </summary>
    [TestMethod]
    public void Build_NoFontSize_IsRefused()
    {
        // Arrange (Given)
        SettingsViewModel editor = new SettingsViewModel(AppSettings.Default) { FontSize = null };

        // Act (When)
        AppSettings? built = editor.Build();

        // Assert (Then)
        Assert.IsNull(
            built,
            "An empty size should not be saved.");
        StringAssert.Contains(
            editor.Problem,
            "font size",
            "The window should say what is wrong.");
    }

    #endregion Public Methods
}
