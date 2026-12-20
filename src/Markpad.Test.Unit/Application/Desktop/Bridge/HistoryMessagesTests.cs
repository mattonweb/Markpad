namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the messages that carry a tab's undo history to another window's page: the
/// <see cref="HistoryMessageWriter"/> flush, the history in <see cref="HostMessageWriter.Load"/>, and the
/// <see cref="PageMessageReader"/> answer.
/// </summary>
[TestClass]
public sealed class HistoryMessagesTests
{
    /// <summary>
    /// What every script starts with: the call to the page's receiver.
    /// </summary>
    private const string CallStart = "window.markpad.receive(";

    /// <summary>
    /// What every script ends with.
    /// </summary>
    private const string CallEnd = ");";

    /// <summary>
    /// The tab every message here is for, as the page writes it.
    /// </summary>
    private const string TabHex = "4f1c2b7e9a0d4c3e8b5f6a7d8e9f0a1b";

    /// <summary>
    /// An undo history as the page might write it; the host never reads inside it.
    /// </summary>
    private const string History = "{\"length\":20,\"field\":{\"done\":[],\"undone\":[]}}";

    /// <summary>
    /// The tab every message here is for.
    /// </summary>
    private static readonly TabId Tab = new TabId(new Guid(TabHex));

    #region Public Methods

    /// <summary>
    /// Unit test to verify that the flush before a move asks the page for the tab's undo history.
    /// </summary>
    [TestMethod]
    public void Flush_Tab_AsksForTheHistory()
    {
        // Arrange (Given)
        // The tab is the class's.

        // Act (When)
        string script = HistoryMessageWriter.Flush(Tab);

        // Assert (Then)
        Assert.AreEqual(
            "flush",
            ReadMember(script, "type"),
            "The type should be flush, which the page answers with flushed.");
        Assert.AreEqual(
            "true",
            ReadMember(script, "history"),
            "The flush should ask for the tab's undo history.");
    }

    /// <summary>
    /// Unit test to verify that a moved tab's load carries its undo history only when the text is at the version the
    /// history was written at.
    /// </summary>
    /// <param name="historyVersion">The version the history was written at.</param>
    /// <param name="carried">Whether the load should carry it.</param>
    [TestMethod]
    [DataRow(4, true)]
    [DataRow(3, false)]
    public void Load_MovedTab_CarriesHistoryOfTheSameVersion(int historyVersion, bool carried)
    {
        // Arrange (Given)
        EditHistory history = new EditHistory { Version = new TextVersion(historyVersion), Json = History };

        // Act (When)
        string script = HostMessageWriter.Load(Snapshot(), PageMode.Source, history);

        // Assert (Then)
        Assert.AreEqual(
            carried ? History : string.Empty,
            ReadMember(script, "history"),
            carried ? "The history should reach the page untouched." : "A history for other text should be left out.");
    }

    /// <summary>
    /// Unit test to verify that the page's answer to a flush before a move carries the history, at the version the
    /// page gave.
    /// </summary>
    [TestMethod]
    public void Read_FlushedWithHistory_ReadsHistoryAtItsVersion()
    {
        // Arrange (Given)
        string body = "{\"type\":\"flushed\",\"tabId\":\"" + TabHex + "\",\"version\":4,\"history\":" + History + "}";

        // Act (When)
        Flushed? flushed = PageMessageReader.Read(body) as Flushed;

        // Assert (Then)
        Assert.AreEqual(
            History,
            flushed?.History?.Json,
            "The history should be kept as the page wrote it.");
        Assert.AreEqual(
            4,
            flushed?.History?.Version.Value,
            "The history should belong to the version the page gave.");
    }

    /// <summary>
    /// Unit test to verify that an answer with no history, or for a tab the page does not hold, carries none.
    /// </summary>
    /// <param name="version">The version the page gave.</param>
    /// <param name="history">The history member, or an empty string for none.</param>
    [TestMethod]
    [DataRow(4, "")]
    [DataRow(-1, ",\"history\":" + History)]
    public void Read_FlushedWithoutHistory_ReadsNone(int version, string history)
    {
        // Arrange (Given)
        string body = "{\"type\":\"flushed\",\"tabId\":\"" + TabHex + "\",\"version\":" + version + history + "}";

        // Act (When)
        Flushed? flushed = PageMessageReader.Read(body) as Flushed;

        // Assert (Then)
        Assert.IsNotNull(
            flushed,
            "The message should be a flush answer.");
        Assert.IsNull(
            flushed.History,
            "The answer should carry no history.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes a loaded tab at version 4.
    /// </summary>
    /// <returns>The tab.</returns>
    private static TabSnapshot Snapshot()
    {
        return new TabSnapshot
        {
            Id = Tab,
            Text = new SessionText("Sow the broad beans."),
            Version = new TextVersion(4),
            Mode = TabMode.Source,
            Cursor = new TextPosition(4),
            ScrollTop = new TextPosition(0),
            Modified = true,
            ReadOnly = false,
            Disk = DiskState.Current,
        };
    }

    /// <summary>
    /// Reads a member of a script's message: a string's value, the JSON of anything else, or an empty string when the
    /// message has no such member.
    /// </summary>
    /// <param name="script">The script.</param>
    /// <param name="name">The member's name.</param>
    /// <returns>The member.</returns>
    private static string ReadMember(string script, string name)
    {
        string json = script.Substring(CallStart.Length, script.Length - CallStart.Length - CallEnd.Length);
        using (JsonDocument document = JsonDocument.Parse(json))
        {
            if (!document.RootElement.TryGetProperty(name, out JsonElement member))
            {
                return string.Empty;
            }

            return member.ValueKind == JsonValueKind.String ? member.GetString() ?? string.Empty : member.GetRawText();
        }
    }

    #endregion Private Methods
}
