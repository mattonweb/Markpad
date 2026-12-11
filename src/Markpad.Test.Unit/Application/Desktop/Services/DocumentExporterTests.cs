namespace Markpad.Test.Unit.Application.Desktop.Services;

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.Services;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Export.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="DocumentExporter"/> saves a diagram's file (PRD NAV-5).
/// </summary>
[TestClass]
public sealed class DocumentExporterTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a saved diagram's bytes are written where the user chose, and the notice says so and
    /// offers to open the file.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveDiagramAsync_Written_SaysSavedAndOffersOpen()
    {
        // Arrange (Given)
        RecordingWriter writer = new RecordingWriter(writes: true);
        DocumentExporter exporter = new DocumentExporter(new UnusedExporter(), new UnusedSettings(), writer);
        NoticeBarViewModel notice = new NoticeBarViewModel(_ => Task.FromResult(true));
        DocumentPath target = Target("garden plan diagram.png");
        byte[] content = [0x89, 0x50, 0x4E, 0x47];

        // Act (When)
        await exporter.SaveDiagramAsync(content, target, notice);

        // Assert (Then)
        Assert.AreEqual(target, writer.Path, "The file should be written where the user chose.");
        CollectionAssert.AreEqual(content, writer.Bytes, "The page's bytes should be written as they are.");
        Assert.AreEqual("Saved garden plan diagram.png.", notice.Message, "The notice should say it was saved.");
        Assert.AreEqual(target, notice.Exported, "The notice should offer to open the file.");
    }

    /// <summary>
    /// Unit test to verify that a diagram the system refused to write is reported, with nothing to open.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveDiagramAsync_Refused_SaysSo()
    {
        // Arrange (Given)
        DocumentExporter exporter =
            new DocumentExporter(new UnusedExporter(), new UnusedSettings(), new RecordingWriter(writes: false));
        NoticeBarViewModel notice = new NoticeBarViewModel(_ => Task.FromResult(true));

        // Act (When)
        await exporter.SaveDiagramAsync([0x3C], Target("garden plan diagram.svg"), notice);

        // Assert (Then)
        Assert.AreEqual(
            "Markpad could not save garden plan diagram.svg: the system refused to write it.",
            notice.Message,
            "The notice should say the file was not saved.");
        Assert.IsFalse(notice.OffersOpen, "The notice should not offer to open a file that was not written.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets a path in the temporary folder, which these tests never write to.
    /// </summary>
    /// <param name="name">The file's name.</param>
    /// <returns>The path.</returns>
    private static DocumentPath Target(string name)
    {
        return new DocumentPath(Path.Combine(Path.GetTempPath(), name));
    }

    #endregion Private Methods

    #region Private Classes

    /// <summary>
    /// A file writer that records the one file it is asked to write, and writes nothing.
    /// </summary>
    private sealed class RecordingWriter : IFileWriter
    {
        /// <summary>
        /// Whether the write succeeds.
        /// </summary>
        private readonly bool _writes;

        /// <summary>
        /// Initializes a new instance of the <see cref="RecordingWriter"/> class.
        /// </summary>
        /// <param name="writes">Whether the write succeeds.</param>
        public RecordingWriter(bool writes)
        {
            this._writes = writes;
        }

        /// <summary>
        /// Gets the path the writer was asked to write, if any.
        /// </summary>
        public DocumentPath? Path { get; private set; }

        /// <summary>
        /// Gets the bytes the writer was asked to write, if any.
        /// </summary>
        public byte[]? Bytes { get; private set; }

        /// <inheritdoc/>
        public Task<bool> WriteAsync(DocumentPath path, byte[] bytes, CancellationToken cancellationToken = default)
        {
            this.Path = path;
            this.Bytes = bytes;
            return Task.FromResult(this._writes);
        }
    }

    /// <summary>
    /// An HTML exporter these tests never ask anything of.
    /// </summary>
    private sealed class UnusedExporter : IHtmlExporter
    {
        /// <inheritdoc/>
        public Task<ExportOutcome> ExportAsync(ExportRequest request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    /// <summary>
    /// A settings store these tests never ask anything of.
    /// </summary>
    private sealed class UnusedSettings : ISettingsStore
    {
        /// <inheritdoc/>
        public event EventHandler? Changed
        {
            add
            {
                // The settings never change in these tests.
            }

            remove
            {
                // The settings never change in these tests.
            }
        }

        /// <inheritdoc/>
        public AppSettings Current => throw new NotSupportedException();

        /// <inheritdoc/>
        public SettingsLoad Load() => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<SettingsSaveStatus> SaveAsync(AppSettings settings, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    #endregion Private Classes
}
