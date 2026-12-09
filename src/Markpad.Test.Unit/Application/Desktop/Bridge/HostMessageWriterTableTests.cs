namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System;
using System.Text.Json;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the table message <see cref="HostMessageWriter"/> writes when the toolbar's size
/// picker chooses a size, and the sizes <see cref="TableSize"/> takes.
/// </summary>
[TestClass]
public sealed class HostMessageWriterTableTests
{
    /// <summary>
    /// The call every script makes, before its message.
    /// </summary>
    private const string CallStart = "window.markpad.receive(";

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a table message is the table command, with its tab, columns and rows.
    /// </summary>
    [TestMethod]
    public void Table_Size_CarriesCommandColumnsAndRows()
    {
        // Arrange (Given)
        TabId tab = new TabId(new Guid("4f1c2b7e-9a0d-4c3e-8b5f-6a7d8e9f0a1b"));

        // Act (When)
        string script = HostMessageWriter.Table(tab, new TableSize(3, 5));

        // Assert (Then)
        StringAssert.StartsWith(script, CallStart, "The script should only call the page's receiver.");
        string json = script.Substring(CallStart.Length, script.Length - CallStart.Length - 2);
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

    #endregion Public Methods
}
