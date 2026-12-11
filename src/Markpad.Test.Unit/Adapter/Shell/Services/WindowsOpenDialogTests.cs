namespace Markpad.Test.Unit.Adapter.Shell.Services;

using System;
using System.Runtime.Versioning;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Adapter.Shell.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the options <see cref="WindowsOpenDialog"/> gives Windows' Open dialog, and the
/// results and values it hands back (PRD OPEN-12). The dialog itself needs a screen and is tried in the app.
/// </summary>
[TestClass]
[SupportedOSPlatform("windows")]
public sealed class WindowsOpenDialogTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that the dialog's options show hidden items and accept only one existing file, whatever
    /// options it started with, and keep the rest of them.
    /// </summary>
    /// <param name="current">The options the dialog starts with.</param>
    [TestMethod]
    [DataRow(0u)]
    [DataRow(0x8u)]
    [DataRow(0x200u)]
    [DataRow(0xFFFFFFFFu)]
    public void OptionsFor_AnyStart_ShowsHiddenItemsAndOneExistingFile(uint current)
    {
        // Arrange (Given)
        const uint Wanted = WindowsOpenDialog.ShowHidden | WindowsOpenDialog.ExistingFilesOnly;

        // Act (When)
        uint options = WindowsOpenDialog.OptionsFor(current);

        // Assert (Then)
        Assert.AreEqual(
            Wanted,
            options & Wanted,
            "Hidden items should show, and only an existing file on disk should be accepted.");
        Assert.AreEqual(
            0u,
            options & WindowsOpenDialog.ManyFiles,
            "Only one file should be chosen at a time.");
        Assert.AreEqual(
            current & ~WindowsOpenDialog.ManyFiles,
            options & current & ~WindowsOpenDialog.ManyFiles,
            "The dialog's other options should be kept.");
    }

    /// <summary>
    /// Unit test to verify that each way the dialog ends says whether it was shown and which file was chosen.
    /// </summary>
    [TestMethod]
    public void Results_EachEnding_SayIfShownAndWhichFile()
    {
        // Arrange (Given)
        ChosenFile file = new ChosenFile(@"C:\Users\gardener\.notes\seed list.md");

        // Act (When)
        OpenDialogResult chose = OpenDialogResult.Chose(file);

        // Assert (Then)
        Assert.IsTrue(chose.Shown, "A dialog in which a file was chosen was shown.");
        Assert.AreEqual(file, chose.File, "The file chosen should be handed back.");
        Assert.IsTrue(OpenDialogResult.Cancelled.Shown, "A cancelled dialog was shown.");
        Assert.IsNull(OpenDialogResult.Cancelled.File, "A cancelled dialog chose no file.");
        Assert.IsFalse(OpenDialogResult.Unavailable.Shown, "A dialog that failed was not shown.");
        Assert.IsNull(OpenDialogResult.Unavailable.File, "A dialog that failed chose no file.");
    }

    /// <summary>
    /// Unit test to verify that a request offering no file type is refused, since the dialog would show no files.
    /// </summary>
    [TestMethod]
    public void OpenDialogRequest_NoTypes_Throws()
    {
        // Act (When) and Assert (Then)
        Assert.ThrowsExactly<ArgumentException>(
            () => new OpenDialogRequest("Open", []),
            "A request with no file type should be refused.");
    }

    /// <summary>
    /// Unit test to verify that a window's handle of zero is refused, since it names no window.
    /// </summary>
    [TestMethod]
    public void OwnerWindow_ZeroHandle_Throws()
    {
        // Act (When) and Assert (Then)
        Assert.ThrowsExactly<ArgumentException>(
            () => new OwnerWindow(IntPtr.Zero),
            "A handle of zero should be refused.");
    }

    /// <summary>
    /// Unit test to verify that an empty path is refused as a chosen file.
    /// </summary>
    [TestMethod]
    public void ChosenFile_EmptyPath_Throws()
    {
        // Act (When) and Assert (Then)
        Assert.ThrowsExactly<ArgumentException>(
            () => new ChosenFile(" "),
            "An empty path should be refused.");
    }

    #endregion Public Methods
}
