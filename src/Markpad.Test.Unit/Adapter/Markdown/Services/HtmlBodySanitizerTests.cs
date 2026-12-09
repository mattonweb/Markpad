namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="HtmlBodySanitizer"/> class.
/// </summary>
[TestClass]
public sealed class HtmlBodySanitizerTests
{
    /// <summary>
    /// The sanitizer under test.
    /// </summary>
    private HtmlBodySanitizer? _sanitizer;

    /// <summary>
    /// Creates the sanitizer before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._sanitizer = new HtmlBodySanitizer();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a text input is removed, since a document is never a form.
    /// </summary>
    [TestMethod]
    public void Sanitize_TextInput_RemovesIt()
    {
        // Arrange (Given)
        string html = "<p>Name: <input type=\"text\" value=\"sample\"></p>";

        // Act (When)
        HtmlFragment result = this._sanitizer!.Sanitize(html);

        // Assert (Then)
        Assert.AreEqual(
            "<p>Name: </p>",
            result.Value,
            "A text input should be removed.");
    }

    /// <summary>
    /// Unit test to verify that a checkbox from raw HTML is kept, as a task list's is, but made read-only.
    /// </summary>
    [TestMethod]
    public void Sanitize_EnabledCheckbox_KeepsItDisabled()
    {
        // Arrange (Given)
        string html = "<p><input type=\"checkbox\" checked> Done</p>";

        // Act (When)
        HtmlFragment result = this._sanitizer!.Sanitize(html);

        // Assert (Then)
        Assert.AreEqual(
            "<p><input type=\"checkbox\" checked=\"\" disabled=\"\"> Done</p>",
            result.Value,
            "A checkbox should be kept and disabled.");
    }

    /// <summary>
    /// Unit test to verify that classes and data attributes are kept, since Markpad's own markup and the page's
    /// render script depend on them.
    /// </summary>
    [TestMethod]
    public void Sanitize_ClassAndDataAttribute_KeepsThem()
    {
        // Arrange (Given)
        string html = "<pre class=\"mermaid\" data-source-from=\"12\">graph TD</pre>";

        // Act (When)
        HtmlFragment result = this._sanitizer!.Sanitize(html);

        // Assert (Then)
        Assert.AreEqual(
            html,
            result.Value,
            "Classes and data attributes should be kept.");
    }

    /// <summary>
    /// Unit test to verify that a style attribute is removed whatever it holds, while the align attribute that
    /// carries table alignment is kept.
    /// </summary>
    [TestMethod]
    public void Sanitize_StyleAndAlign_KeepsOnlyAlign()
    {
        // Arrange (Given)
        string html = "<table><tbody><tr><td align=\"right\" style=\"text-align: right; position: fixed\">1</td></tr></tbody></table>";

        // Act (When)
        HtmlFragment result = this._sanitizer!.Sanitize(html);

        // Assert (Then)
        Assert.AreEqual(
            "<table><tbody><tr><td align=\"right\">1</td></tr></tbody></table>",
            result.Value,
            "The style attribute should be removed and align kept.");
    }

    /// <summary>
    /// Unit test to verify that relative, fragment, https and mailto addresses are kept, while a javascript address
    /// is removed from the link that held it.
    /// </summary>
    [TestMethod]
    public void Sanitize_LinkAddresses_KeepsOnlySafeSchemes()
    {
        // Arrange (Given)
        string html = "<a href=\"notes/plan.md\">1</a><a href=\"#top\">2</a><a href=\"https://example.com\">3</a>"
            + "<a href=\"mailto:planner@example.com\">4</a><a href=\"javascript:alert(1)\">5</a>";

        // Act (When)
        HtmlFragment result = this._sanitizer!.Sanitize(html);

        // Assert (Then)
        Assert.AreEqual(
            "<a href=\"notes/plan.md\">1</a><a href=\"#top\">2</a><a href=\"https://example.com\">3</a>"
            + "<a href=\"mailto:planner@example.com\">4</a><a>5</a>",
            result.Value,
            "Relative, fragment, https and mailto addresses should stay; javascript should go.");
    }

    /// <summary>
    /// Unit test to verify that an image keeps a <c>markpad:</c> address, the scheme Linux serves images from, while
    /// a link loses one.
    /// </summary>
    [TestMethod]
    public void Sanitize_MarkpadScheme_KeepsItOnImagesOnly()
    {
        // Arrange (Given)
        string html = "<img src=\"markpad://resource/0123/bed.png\"><a href=\"markpad://app/document.html\">1</a>";

        // Act (When)
        HtmlFragment result = this._sanitizer!.Sanitize(html);

        // Assert (Then)
        Assert.AreEqual(
            "<img src=\"markpad://resource/0123/bed.png\"><a>1</a>",
            result.Value,
            "The image's markpad address should stay; the link's should go.");
    }

    /// <summary>
    /// Unit test to verify that null HTML is refused.
    /// </summary>
    [TestMethod]
    public void Sanitize_NullHtml_ThrowsArgumentNullException()
    {
        // Arrange (Given)
        string? html = null;
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            this._sanitizer!.Sanitize(html!);
        }
        catch (ArgumentNullException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            "Sanitize should throw ArgumentNullException when the HTML is null.");
    }

    #endregion Public Methods
}
