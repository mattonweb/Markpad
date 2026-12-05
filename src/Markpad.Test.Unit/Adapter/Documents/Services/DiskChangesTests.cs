namespace Markpad.Test.Unit.Adapter.Documents.Services;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="DiskChanges"/> describes a watched file after an event
/// (docs/SDD.md section 5.5).
/// </summary>
[TestClass]
public sealed class DiskChangesTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that each read outcome gives the change the watcher reports, and an unreadable file gives
    /// none.
    /// </summary>
    /// <param name="status">The read's status.</param>
    /// <param name="expected">The change kind expected, or <see langword="null"/> for no report.</param>
    [TestMethod]
    [DataRow(ReadStatus.NotFound, DiskChangeKind.Deleted)]
    [DataRow(ReadStatus.TooLarge, DiskChangeKind.TooLarge)]
    [DataRow(ReadStatus.NotText, null)]
    [DataRow(ReadStatus.Unreadable, null)]
    public void From_Status_GivesChangeKind(ReadStatus status, DiskChangeKind? expected)
    {
        // Arrange (Given)
        ReadOutcome outcome = new ReadOutcome { Status = status };

        // Act (When)
        DiskChange? change = DiskChanges.From(DocumentsAdapterTestHost.Note, outcome);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            change?.Kind,
            $"A read that is {status} should report {expected}.");
    }

    /// <summary>
    /// Unit test to verify that a file read after a change is reported with its content, so the caller can compare
    /// its hash and reload it without reading again.
    /// </summary>
    [TestMethod]
    public void From_Loaded_CarriesDocument()
    {
        // Arrange (Given)
        LoadedDocument document = new LoadedDocument
        {
            RealPath = DocumentsAdapterTestHost.Note,
            Text = new SessionText("Beans"),
            Format = new TextFormat { Encoding = CodePage.Utf8, ByteOrderMark = false, LineEndings = LineEndings.None },
            Hash = new ContentHash(new string('b', 64)),
            ReadOnly = false,
        };
        ReadOutcome outcome = new ReadOutcome { Status = ReadStatus.Loaded, Document = document };

        // Act (When)
        DiskChange? change = DiskChanges.From(DocumentsAdapterTestHost.Note, outcome);

        // Assert (Then)
        Assert.AreEqual(
            new DiskChange { Kind = DiskChangeKind.Changed, Path = DocumentsAdapterTestHost.Note, Document = document },
            change,
            "The change should carry the file as read.");
    }

    #endregion Public Methods
}
