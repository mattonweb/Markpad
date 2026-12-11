namespace Markpad.Test.Unit.Adapter.Shell.Services;

using System;
using System.Runtime.Versioning;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Adapter.Shell.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the options <see cref="WindowsSaveDialog"/> gives Windows' Save dialog, the file
/// type it reads back, and the requests and results it takes and gives (PRD OPEN-12). The dialog itself needs a
/// screen and is tried in the app.
/// </summary>
[TestClass]
[SupportedOSPlatform("windows")]
public sealed class WindowsSaveDialogTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that the dialog's options show hidden items and ask before a file on disk is replaced,
    /// whatever options it started with, and keep the rest of them.
    /// </summary>
    /// <param name="current">The options the dialog starts with.</param>
    [TestMethod]
    [DataRow(0u)]
    [DataRow(0x8u)]
    [DataRow(0x8002u)]
    [DataRow(0xFFFFFFFFu)]
    public void OptionsFor_AnyStart_ShowsHiddenItemsAndAsksBeforeReplacing(uint current)
    {
        // Arrange (Given)
        const uint Wanted = WindowsOpenDialog.ShowHidden | WindowsSaveDialog.FileOnDisk;

        // Act (When)
        uint options = WindowsSaveDialog.OptionsFor(current);

        // Assert (Then)
        Assert.AreEqual(Wanted, options & Wanted, "Hidden items should show, and replacing a file should ask first.");
        Assert.AreEqual(current, options & current, "The dialog's other options should be kept.");
    }

    /// <summary>
    /// Unit test to verify that the place Windows gives, counted from 1, names the file type offered there, and that a
    /// place outside those offered names the first.
    /// </summary>
    /// <param name="place">The place Windows gives.</param>
    /// <param name="expected">The name of the type it should name.</param>
    [TestMethod]
    [DataRow(1u, "Web page, single file")]
    [DataRow(2u, "Web page, with a folder")]
    [DataRow(0u, "Web page, single file")]
    [DataRow(3u, "Web page, single file")]
    public void TypeAt_Place_NamesTheTypeOffered(uint place, string expected)
    {
        // Arrange (Given)
        DialogFileType[] types =
        [
            new DialogFileType("Web page, single file", "*.html"),
            new DialogFileType("Web page, with a folder", "*.html"),
        ];
        SaveDialogRequest request = new SaveDialogRequest("Export as HTML", types);

        // Act (When)
        DialogFileType type = WindowsSaveDialog.TypeAt(request, place);

        // Assert (Then)
        Assert.AreEqual(expected, type.Name, "The place should name the type offered there, or the first.");
    }

    /// <summary>
    /// Unit test to verify that each way the dialog ends says whether it was shown, and which file and type were
    /// chosen.
    /// </summary>
    [TestMethod]
    public void Results_EachEnding_SayIfShownAndWhatWasChosen()
    {
        // Arrange (Given)
        ChosenFile file = new ChosenFile(@"C:\Users\gardener\.notes\seed list.md");
        DialogFileType markdown = new DialogFileType("Markdown", "*.md;*.markdown");

        // Act (When)
        SaveDialogResult chose = SaveDialogResult.Chose(file, markdown);

        // Assert (Then)
        Assert.IsTrue(chose.Shown, "A dialog in which a file was chosen was shown.");
        Assert.AreEqual(file, chose.File, "The file chosen should be handed back.");
        Assert.AreEqual(markdown, chose.Type, "The type chosen should be handed back.");
        Assert.IsTrue(SaveDialogResult.Cancelled.Shown, "A cancelled dialog was shown.");
        Assert.IsNull(SaveDialogResult.Cancelled.File, "A cancelled dialog chose no file.");
        Assert.IsFalse(SaveDialogResult.Unavailable.Shown, "A dialog that failed was not shown.");
        Assert.IsNull(SaveDialogResult.Unavailable.Type, "A dialog that failed chose no type.");
    }

    /// <summary>
    /// Unit test to verify that a request offering no file type is refused, since the dialog would have none to save as.
    /// </summary>
    [TestMethod]
    public void SaveDialogRequest_NoTypes_Throws()
    {
        // Act (When) and Assert (Then)
        Assert.ThrowsExactly<ArgumentException>(
            () => new SaveDialogRequest("Save As", []),
            "A request with no file type should be refused.");
    }

    /// <summary>
    /// Unit test to verify that a file type with no patterns is refused.
    /// </summary>
    [TestMethod]
    public void DialogFileType_EmptyPatterns_Throws()
    {
        // Act (When) and Assert (Then)
        Assert.ThrowsExactly<ArgumentException>(
            () => new DialogFileType("Markdown", " "),
            "A file type with no patterns should be refused.");
    }

    #endregion Public Methods
}
