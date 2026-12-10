namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System.Text.Json;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="PrintMessageWriter"/> class.
/// </summary>
[TestClass]
public sealed class PrintMessageWriterTests
{
    /// <summary>
    /// What every script starts with: the call to the page's receiver.
    /// </summary>
    private const string CallStart = "window.markpad.receive(";

    /// <summary>
    /// What every script ends with.
    /// </summary>
    private const string CallEnd = ");";

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a print message carries the document's title and HTML as written.
    /// </summary>
    [TestMethod]
    public void Print_Document_CarriesTitleAndBody()
    {
        // Arrange (Given)
        HtmlFragment body = new HtmlFragment("<h1 id=\"sowing\">Sowing</h1></script>");

        // Act (When)
        string script = PrintMessageWriter.Print("Garden \"plan\"", body);

        // Assert (Then)
        Assert.AreEqual(
            "print",
            ReadMember(script, "type"),
            "The type should be print.");
        Assert.AreEqual(
            "Garden \"plan\"",
            ReadMember(script, "title"),
            "The title should arrive unchanged.");
        Assert.AreEqual(
            body.Value,
            ReadMember(script, "body"),
            "The HTML should arrive unchanged.");
    }

    /// <summary>
    /// Unit test to verify that a plain-text print message carries the document's title and its text as written,
    /// markup included, for the page to set as text.
    /// </summary>
    [TestMethod]
    public void PrintText_Document_CarriesTitleAndText()
    {
        // Arrange (Given)
        string text = "Sow <b>beans</b> in May.\r\n\tWater \"daily\".</script>";

        // Act (When)
        string script = PrintMessageWriter.PrintText("seeds.txt", text);

        // Assert (Then)
        Assert.AreEqual(
            "printText",
            ReadMember(script, "type"),
            "The type should be printText.");
        Assert.AreEqual(
            "seeds.txt",
            ReadMember(script, "title"),
            "The title should be the file's whole name.");
        Assert.AreEqual(
            text,
            ReadMember(script, "text"),
            "The text should arrive unchanged.");
    }

    /// <summary>
    /// Unit test to verify that a rich-text copy message carries the document's HTML as written.
    /// </summary>
    [TestMethod]
    public void CopyRichText_Document_CarriesBody()
    {
        // Arrange (Given)
        HtmlFragment body = new HtmlFragment("<h2 id=\"beans\">Beans</h2><p>Sow in May.</p></script>");

        // Act (When)
        string script = PrintMessageWriter.CopyRichText(body);

        // Assert (Then)
        Assert.AreEqual(
            "copyRichText",
            ReadMember(script, "type"),
            "The type should be copyRichText.");
        Assert.AreEqual(
            body.Value,
            ReadMember(script, "body"),
            "The HTML should arrive unchanged.");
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
            return document.RootElement.GetProperty(name).GetString() ?? string.Empty;
        }
    }

    #endregion Private Methods
}
