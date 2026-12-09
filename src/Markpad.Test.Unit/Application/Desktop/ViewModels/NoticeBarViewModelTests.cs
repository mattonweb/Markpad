namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="NoticeBarViewModel"/> offers Open after an export, and opens the
/// file the export wrote.
/// </summary>
[TestClass]
public sealed class NoticeBarViewModelTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that an export's notice offers Open for the file it wrote.
    /// </summary>
    [TestMethod]
    public void ShowExported_File_OffersOpen()
    {
        // Arrange (Given)
        NoticeBarViewModel notice = new NoticeBarViewModel(new RecordingLauncher(accepts: true).LaunchAsync);
        DocumentPath file = Exported("notes.html");

        // Act (When)
        notice.ShowExported("Exported notes.html.", file);

        // Assert (Then)
        Assert.AreEqual("Exported notes.html.", notice.Message, "The export's message should show.");
        Assert.IsTrue(notice.OffersOpen, "The bar should offer Open.");
        Assert.AreEqual(file, notice.Exported, "Open should be for the file the export wrote.");
    }

    /// <summary>
    /// Unit test to verify that another message, or dismissing the bar, stops offering Open.
    /// </summary>
    /// <param name="message">The next message, empty for dismissing.</param>
    [TestMethod]
    [DataRow("Saved notes.md.")]
    [DataRow("")]
    public void Show_AfterExport_StopsOfferingOpen(string message)
    {
        // Arrange (Given)
        NoticeBarViewModel notice = new NoticeBarViewModel(new RecordingLauncher(accepts: true).LaunchAsync);
        notice.ShowExported("Exported notes.html.", Exported("notes.html"));

        // Act (When)
        notice.Show(message);

        // Assert (Then)
        Assert.IsFalse(notice.OffersOpen, "The bar should not offer Open once the export's message is gone.");
        Assert.IsNull(notice.Exported, "No file should be left to open.");
    }

    /// <summary>
    /// Unit test to verify that an update found while the export's message shows leaves Open offered.
    /// </summary>
    [TestMethod]
    public void ShowUpdate_WhileExportShows_KeepsOfferingOpen()
    {
        // Arrange (Given)
        NoticeBarViewModel notice = new NoticeBarViewModel(new RecordingLauncher(accepts: true).LaunchAsync);
        notice.ShowExported("Exported notes.pdf.", Exported("notes.pdf"));

        // Act (When)
        notice.ShowUpdate("Markpad 2026.1210.1 is ready.");

        // Assert (Then)
        Assert.AreEqual("Exported notes.pdf.", notice.Message, "The export's message should stay until it goes.");
        Assert.IsTrue(notice.OffersOpen, "The bar should still offer Open.");
    }

    /// <summary>
    /// Unit test to verify that Open hands the exported file to Windows and leaves the message as it was.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenExportedCommand_Accepted_OpensFile()
    {
        // Arrange (Given)
        RecordingLauncher launcher = new RecordingLauncher(accepts: true);
        NoticeBarViewModel notice = new NoticeBarViewModel(launcher.LaunchAsync);
        DocumentPath file = Exported("notes.html");
        notice.ShowExported("Exported notes.html.", file);

        // Act (When)
        await notice.OpenExportedCommand.ExecuteAsync(null);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { new FilePath(file.Value) },
            launcher.Opened,
            "The exported file should open in its default app.");
        Assert.AreEqual("Exported notes.html.", notice.Message, "The export's message should stay.");
    }

    /// <summary>
    /// Unit test to verify that when the system refuses the file, the bar says so and stops offering Open.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenExportedCommand_Refused_SaysSystemCouldNotOpen()
    {
        // Arrange (Given)
        NoticeBarViewModel notice = new NoticeBarViewModel(new RecordingLauncher(accepts: false).LaunchAsync);
        notice.ShowExported("Exported notes.pdf.", Exported("notes.pdf"));

        // Act (When)
        await notice.OpenExportedCommand.ExecuteAsync(null);

        // Assert (Then)
        Assert.AreEqual(
            "The system could not open notes.pdf.",
            notice.Message,
            "The bar should say the system refused.");
        Assert.IsFalse(notice.OffersOpen, "The bar should not offer Open again.");
    }

    /// <summary>
    /// Unit test to verify that with no export showing, Open hands nothing to Windows.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OpenExportedCommand_NoExport_OpensNothing()
    {
        // Arrange (Given)
        RecordingLauncher launcher = new RecordingLauncher(accepts: true);
        NoticeBarViewModel notice = new NoticeBarViewModel(launcher.LaunchAsync);
        notice.Show("Saved notes.md.");

        // Act (When)
        await notice.OpenExportedCommand.ExecuteAsync(null);

        // Assert (Then)
        Assert.IsEmpty(launcher.Opened, "Nothing should open without an export.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets a file an export wrote, in the temporary folder.
    /// </summary>
    /// <param name="name">The file's name.</param>
    /// <returns>The file's full path.</returns>
    private static DocumentPath Exported(string name)
    {
        return new DocumentPath(Path.Combine(Path.GetTempPath(), name));
    }

    #endregion Private Methods

    /// <summary>
    /// Records the files handed to Windows, and accepts or refuses them all.
    /// </summary>
    private sealed class RecordingLauncher
    {
        /// <summary>
        /// Whether Windows accepts the files.
        /// </summary>
        private readonly bool _accepts;

        /// <summary>
        /// Initializes a new instance of the <see cref="RecordingLauncher"/> class.
        /// </summary>
        /// <param name="accepts">Whether Windows accepts the files.</param>
        public RecordingLauncher(bool accepts)
        {
            this._accepts = accepts;
        }

        /// <summary>
        /// Gets the files handed to Windows, in order.
        /// </summary>
        public List<FilePath> Opened { get; } = [];

        /// <summary>
        /// Records a file handed to Windows.
        /// </summary>
        /// <param name="file">The file.</param>
        /// <returns>Whether Windows accepted it.</returns>
        public Task<bool> LaunchAsync(FilePath file)
        {
            this.Opened.Add(file);
            return Task.FromResult(this._accepts);
        }
    }
}
