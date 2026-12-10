namespace Markpad.Test.Unit.Application.Desktop.Views;

using System;
using System.Text;
using Markpad.Application.Desktop.Views;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="ClipboardHtml"/> class.
/// </summary>
[TestClass]
public sealed class ClipboardHtmlTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that Windows' HTML format gives the byte offsets of the document and of the fragment, counted
    /// in UTF-8, so text beyond ASCII does not move them.
    /// </summary>
    [TestMethod]
    public void WindowsFormat_Fragment_OffsetsFindIt()
    {
        // Arrange (Given)
        string html = "<p style=\"color: #1f2328\">Sow the beans — in May ☑</p>";

        // Act (When)
        byte[] bytes = ClipboardHtml.WindowsFormat(html);

        // Assert (Then)
        string text = Encoding.UTF8.GetString(bytes);
        int start = Offset(text, "StartFragment");
        Assert.AreEqual(
            html,
            Encoding.UTF8.GetString(bytes, start, Offset(text, "EndFragment") - start),
            "The fragment's offsets should find the fragment.");
        Assert.AreEqual(
            "<html><body>",
            Encoding.UTF8.GetString(bytes, Offset(text, "StartHTML"), "<html><body>".Length),
            "The document's start should find the document.");
        Assert.AreEqual(
            bytes.Length,
            Offset(text, "EndHTML"),
            "The document's end should be the end of the bytes.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads one of the header's offsets.
    /// </summary>
    /// <param name="text">The format, as text.</param>
    /// <param name="name">The offset's name.</param>
    /// <returns>The offset.</returns>
    private static int Offset(string text, string name)
    {
        int start = text.IndexOf(name + ":", StringComparison.Ordinal) + name.Length + 1;
        return int.Parse(text.AsSpan(start, 10), provider: null);
    }

    #endregion Private Methods
}
