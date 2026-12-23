namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the messages <see cref="EditMessageWriter"/> writes: the table the toolbar's size
/// picker chooses, with the sizes <see cref="TableSize"/> takes, text inserted at the cursor, and the problem list.
/// </summary>
[TestClass]
public sealed class EditMessageWriterTests
{
    /// <summary>
    /// The call every script makes, before its message.
    /// </summary>
    private const string CallStart = "window.markpad.receive(";

    /// <summary>
    /// What every script ends with.
    /// </summary>
    private const string CallEnd = ");";

    /// <summary>
    /// The tab every message here is for.
    /// </summary>
    private static readonly TabId Tab = new TabId(new Guid("4f1c2b7e-9a0d-4c3e-8b5f-6a7d8e9f0a1b"));

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a table message is the table command, with its tab, columns and rows.
    /// </summary>
    [TestMethod]
    public void Table_Size_CarriesCommandColumnsAndRows()
    {
        // Arrange (Given)
        TabId tab = Tab;

        // Act (When)
        string script = EditMessageWriter.Table(tab, new TableSize(3, 5));

        // Assert (Then)
        StringAssert.StartsWith(script, CallStart, "The script should only call the page's receiver.");
        string json = script.Substring(CallStart.Length, script.Length - CallStart.Length - CallEnd.Length);
        using (JsonDocument message = JsonDocument.Parse(json))
        {
            JsonElement root = message.RootElement;
            Assert.AreEqual("command", root.GetProperty("type").GetString(), "The message should be a command.");
            Assert.AreEqual(tab.ToString(), root.GetProperty("tabId").GetString(), "The message should name its tab.");
            Assert.AreEqual("table", root.GetProperty("command").GetString(), "The command should be the table.");
            Assert.AreEqual(3, root.GetProperty("columns").GetInt32(), "The message should carry the columns.");
            Assert.AreEqual(5, root.GetProperty("rows").GetInt32(), "The message should carry the rows.");
        }
    }

    /// <summary>
    /// Unit test to verify that a size outside the picker's grid is refused.
    /// </summary>
    /// <param name="columns">The columns.</param>
    /// <param name="rows">The rows.</param>
    [TestMethod]
    [DataRow(0, 2)]
    [DataRow(2, 0)]
    [DataRow(TableSize.Largest + 1, 2)]
    [DataRow(2, TableSize.Largest + 1)]
    public void TableSize_OutsideGrid_Throws(int columns, int rows)
    {
        // Arrange (Given)
        // Act (When)
        // Assert (Then)
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => new TableSize(columns, rows),
            "A size outside the grid should be refused.");
    }

    /// <summary>
    /// Unit test to verify that inserted text reaches the page as written, quotes and line breaks included.
    /// </summary>
    [TestMethod]
    public void InsertText_Link_CarriesTextAsWritten()
    {
        // Arrange (Given)
        string text = "![\"plan\"](assets/plan.png)</script>\n";

        // Act (When)
        string script = EditMessageWriter.InsertText(Tab, text);

        // Assert (Then)
        Assert.AreEqual(
            "insertText",
            ReadMember(script, "type"),
            "The type should be insertText.");
        Assert.AreEqual(
            text,
            ReadMember(script, "text"),
            "The text should arrive unchanged.");
        Assert.AreEqual(
            "false",
            ReadMember(script, "blocks"),
            "The text should go in at the cursor as it is.");
    }

    /// <summary>
    /// Unit test to verify that inserted blocks reach the page marked as blocks, so it puts them on lines of their own.
    /// </summary>
    [TestMethod]
    public void InsertBlocks_List_MarksTextAsBlocks()
    {
        // Arrange (Given)
        string text = "- Beans\n- Peas";

        // Act (When)
        string script = EditMessageWriter.InsertBlocks(Tab, text);

        // Assert (Then)
        Assert.AreEqual(
            "true",
            ReadMember(script, "blocks"),
            "The text should be marked as blocks.");
    }

    /// <summary>
    /// Unit test to verify that the message for the list of problems names its type and its tab.
    /// </summary>
    [TestMethod]
    public void ProblemList_Tab_NamesTheTab()
    {
        // Arrange (Given)
        TabId tab = Tab;

        // Act (When)
        string script = EditMessageWriter.ProblemList(tab);

        // Assert (Then)
        Assert.AreEqual("problemList", ReadMember(script, "type"), "The message should ask for the list.");
        Assert.AreEqual(tab.ToString(), ReadMember(script, "tabId"), "The message should name its tab.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads one member of the message a script delivers.
    /// </summary>
    /// <param name="script">The script.</param>
    /// <param name="name">The member's name.</param>
    /// <returns>The member's value, as text.</returns>
    private static string ReadMember(string script, string name)
    {
        string json = script.Substring(CallStart.Length, script.Length - CallStart.Length - CallEnd.Length);
        using (JsonDocument document = JsonDocument.Parse(json))
        {
            JsonElement member = document.RootElement.GetProperty(name);
            return member.ValueKind == JsonValueKind.String ? member.GetString() ?? string.Empty : member.GetRawText();
        }
    }

    #endregion Private Methods
}
