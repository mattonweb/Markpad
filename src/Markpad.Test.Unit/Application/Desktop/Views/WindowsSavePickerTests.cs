namespace Markpad.Test.Unit.Application.Desktop.Views;

using System;
using System.Linq;
using System.Runtime.Versioning;
using Avalonia.Platform.Storage;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Application.Desktop.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="WindowsSavePicker"/> describes Avalonia's save options to Windows'
/// Save dialog, and hands back what was chosen in Avalonia's terms (PRD OPEN-12).
/// </summary>
[TestClass]
[SupportedOSPlatform("windows")]
public sealed class WindowsSavePickerTests
{
    /// <summary>
    /// The window the dialog belongs to; any handle but zero.
    /// </summary>
    private static readonly OwnerWindow Owner = new OwnerWindow(new IntPtr(42));

    #region Public Methods

    /// <summary>
    /// Unit test to verify that the dialog is asked for the options' title, name, extension, folder and file types.
    /// </summary>
    [TestMethod]
    public void Pick_Options_AsksTheDialogForThem()
    {
        // Arrange (Given)
        FakeSaveDialog dialog = new FakeSaveDialog(SaveDialogResult.Cancelled);
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Save As",
            SuggestedFileName = "Garden plan.md",
            DefaultExtension = "md",
            FileTypeChoices =
            [
                new FilePickerFileType("Markdown") { Patterns = ["*.md", "*.markdown"] },
                new FilePickerFileType("Anything"),
            ],
        };

        // Act (When)
        _ = WindowsSavePicker.Pick(dialog, Owner, options, @"C:\Users\gardener\.notes");

        // Assert (Then)
        SaveDialogRequest request = dialog.Asked ?? throw new AssertFailedException("The dialog should be shown.");
        Assert.AreEqual("Save As", request.Title, "The title should be the options'.");
        Assert.AreEqual("Garden plan.md", request.SuggestedName, "The name suggested should be the options'.");
        Assert.AreEqual("md", request.DefaultExtension, "The extension should be the options'.");
        Assert.AreEqual(@"C:\Users\gardener\.notes", request.Folder, "The folder should be the one given.");
        CollectionAssert.AreEqual(
            new[] { "*.md;*.markdown", "*.*" },
            request.Types.Select(type => type.Patterns).ToArray(),
            "The types' patterns should be joined, and a type with none should offer every file.");
    }

    /// <summary>
    /// Unit test to verify that the file and type chosen are handed back as the path and Avalonia's type.
    /// </summary>
    [TestMethod]
    public void Pick_FileChosen_GivesItsPathAndAvaloniasType()
    {
        // Arrange (Given)
        FilePickerFileType single = new FilePickerFileType("Web page, single file") { Patterns = ["*.html"] };
        FilePickerFileType folder = new FilePickerFileType("Web page, with a folder") { Patterns = ["*.html"] };
        FilePickerSaveOptions options = new FilePickerSaveOptions { FileTypeChoices = [single, folder] };
        FakeSaveDialog dialog = new FakeSaveDialog(
            SaveDialogResult.Chose(
                new ChosenFile(@"C:\Users\gardener\.notes\seed list.html"),
                new SaveFileType("Web page, with a folder", "*.html")));

        // Act (When)
        (bool shown, string? path, FilePickerFileType? type) = WindowsSavePicker.Pick(dialog, Owner, options, null);

        // Assert (Then)
        Assert.IsTrue(shown, "The dialog was shown.");
        Assert.AreEqual(@"C:\Users\gardener\.notes\seed list.html", path, "The path chosen should be handed back.");
        Assert.AreSame(folder, type, "The type chosen should be Avalonia's type of that name.");
    }

    /// <summary>
    /// Unit test to verify that a dialog that could not be shown says so, so Avalonia's is shown instead.
    /// </summary>
    [TestMethod]
    public void Pick_DialogUnavailable_SaysNotShown()
    {
        // Arrange (Given)
        FakeSaveDialog dialog = new FakeSaveDialog(SaveDialogResult.Unavailable);
        FilePickerSaveOptions options = new FilePickerSaveOptions { FileTypeChoices = [FilePickerFileTypes.Pdf] };

        // Act (When)
        (bool shown, string? path, FilePickerFileType? type) = WindowsSavePicker.Pick(dialog, Owner, options, null);

        // Assert (Then)
        Assert.IsFalse(shown, "A dialog that failed was not shown.");
        Assert.IsNull(path, "A dialog that failed chose no path.");
        Assert.IsNull(type, "A dialog that failed chose no type.");
    }

    #endregion Public Methods

    /// <summary>
    /// A Save dialog that keeps what it was asked to show and ends as told.
    /// </summary>
    private sealed class FakeSaveDialog : ISaveDialog
    {
        /// <summary>
        /// How the dialog ends.
        /// </summary>
        private readonly SaveDialogResult _result;

        /// <summary>
        /// Initializes a new instance of the <see cref="FakeSaveDialog"/> class.
        /// </summary>
        /// <param name="result">How the dialog ends.</param>
        public FakeSaveDialog(SaveDialogResult result)
        {
            this._result = result;
        }

        /// <summary>
        /// Gets what the dialog was last asked to show, or <see langword="null"/> before it is shown.
        /// </summary>
        public SaveDialogRequest? Asked { get; private set; }

        /// <inheritdoc/>
        public SaveDialogResult Show(OwnerWindow owner, SaveDialogRequest request)
        {
            this.Asked = request;
            return this._result;
        }
    }
}
