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
