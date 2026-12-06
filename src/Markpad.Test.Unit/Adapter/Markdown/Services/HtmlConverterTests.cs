namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="HtmlConverter"/> writes pasted HTML as Markdown.
/// </summary>
[TestClass]
public sealed class HtmlConverterTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that each kind of formatting in pasted HTML is written as the Markdown for it.
    /// </summary>
    /// <param name="html">The pasted HTML.</param>
    /// <param name="expected">The expected Markdown.</param>
    [TestMethod]
    [DataRow(
        "<h2>Planting</h2><p>Sow <b>beans</b> in <em>May</em>.</p>",
        "## Planting\n\nSow **beans** in *May*.",
        DisplayName = "Heading, bold and italic")]
    [DataRow(
        "<p>See <a href=\"https://example.com/seeds\">the seed list</a>.</p>",
        "See [the seed list](https://example.com/seeds).",
        DisplayName = "Link")]
    [DataRow(
        "<ul><li>Beans<ul><li>Runner</li></ul></li><li>Peas</li></ul>",
        "- Beans\n  - Runner\n- Peas",
        DisplayName = "Nested list")]
    [DataRow(
        "<ol start=\"3\"><li>Water</li><li>Weed</li></ol>",
        "3. Water\n4. Weed",
        DisplayName = "Numbered list with its start")]
    [DataRow(
        "<ul><li><input type=\"checkbox\" checked> Dig</li><li><input type=\"checkbox\"> Sow</li></ul>",
        "- [x] Dig\n- [ ] Sow",
        DisplayName = "Task list")]
    [DataRow(
        "<blockquote><p>Rows</p><p>Beds</p></blockquote>",
        "> Rows\n>\n> Beds",
        DisplayName = "Quote")]
    [DataRow(
        "<pre><code class=\"language-js\">let rows = 3;\n</code></pre>",
        "```js\nlet rows = 3;\n```",
        DisplayName = "Code block with its language")]
    [DataRow(
        "<p>Run <code>dig</code> first</p>",
        "Run `dig` first",
        DisplayName = "Inline code")]
    [DataRow(
        "<table><tr><th>Crop</th><th>Rows</th></tr><tr><td>Beans</td><td>3 | 4</td></tr></table>",
        "| Crop | Rows |\n| --- | --- |\n| Beans | 3 \\| 4 |",
        DisplayName = "Table")]
    [DataRow(
        "<p><b>Cost</b>: *5* [a] 1_000 snake_case $2</p>",
        "**Cost**: \\*5\\* \\[a\\] 1_000 snake_case \\$2",
        DisplayName = "Markdown characters in text")]
    [DataRow(
        "<p><i>Note</i></p><p># not a heading</p><p>1. not a list</p>",
        "*Note*\n\n\\# not a heading\n\n1\\. not a list",
        DisplayName = "Line starts that would read as blocks")]
    [DataRow(
        "<p><b>Rows</b><br>Beds</p>",
        "**Rows**\\\nBeds",
        DisplayName = "Line break")]
    [DataRow(
        "<p>Sow<b> beans </b>now</p>",
        "Sow **beans** now",
        DisplayName = "Spaces outside emphasis")]
    [DataRow(
        "<p><img src=\"https://example.com/bed.png\" alt=\"Bed\"></p>",
        "![Bed](https://example.com/bed.png)",
        DisplayName = "Image")]
    [DataRow(
        "<p><img src=\"data:image/png;base64,AAAA\" alt=\"Bed\"></p>",
        "Bed",
        DisplayName = "Image written into the HTML")]
    [DataRow(
        "<h2><a class=\"anchor\" href=\"#planting\"></a>Planting</h2>",
        "## Planting",
        DisplayName = "Heading with an empty anchor")]
    [DataRow(
        "<p>Area <span class=\"katex\"><span class=\"katex-mathml\"><math><semantics>"
        + "<annotation encoding=\"application/x-tex\">a^2</annotation></semantics></math></span>"
        + "<span class=\"katex-html\">a2</span></span></p>",
        "Area $a^2$",
        DisplayName = "Math from Read mode")]
    [DataRow(
        "<b style=\"font-weight:normal;\" id=\"docs-internal-guid-1\"><p><span style=\"font-weight:700\">Beans</span>"
        + " grow</p><br><p><span style=\"font-style:italic\">Peas</span> climb</p></b>",
        "**Beans** grow\n\n*Peas* climb",
        DisplayName = "Google Docs")]
    public void ToMarkdown_FormattedHtml_WritesMarkdown(string html, string expected)
    {
        // Arrange (Given)
        HtmlConverter converter = new HtmlConverter();

        // Act (When)
        PastedMarkdown? markdown = converter.ToMarkdown(new PastedHtml(html));

        // Assert (Then)
        Assert.AreEqual(
            expected,
            markdown?.Markdown.Value,
            "The HTML should be written as this Markdown.");
    }

    /// <summary>
    /// Unit test to verify that Word's list paragraphs are written as a list, nested by their levels, with Word's own
    /// markers left out.
    /// </summary>
    [TestMethod]
    public void ToMarkdown_WordList_WritesNestedList()
    {
        // Arrange (Given)
        const string html =
            "<html xmlns:w=\"urn:schemas-microsoft-com:office:word\"><head><style>"
            + "@list l0:level1 {mso-level-number-format:bullet;}</style></head><body>\n"
            + "<p style=\"mso-list:l0 level1 lfo1\"><span style=\"mso-list:Ignore\">-</span>Beans</p>\n"
            + "<p style=\"mso-list:l0 level2 lfo1\"><span style=\"mso-list:Ignore\">a.</span>Runner</p>\n"
            + "<p style=\"mso-list:l0 level1 lfo1\"><span style=\"mso-list:Ignore\">-</span>Peas</p>\n"
            + "</body></html>";
        HtmlConverter converter = new HtmlConverter();

        // Act (When)
        PastedMarkdown? markdown = converter.ToMarkdown(new PastedHtml(html));

        // Assert (Then)
        Assert.AreEqual(
            "- Beans\n  1. Runner\n- Peas",
            markdown?.Markdown.Value,
            "Word's list should become a bulleted list with a numbered list inside it.");
    }

    /// <summary>
    /// Unit test to verify that only a single paragraph is marked as going in at the cursor, and anything else as
    /// needing lines of its own.
    /// </summary>
    /// <param name="html">The pasted HTML.</param>
    /// <param name="expected">Whether the Markdown should be inline.</param>
    [TestMethod]
    [DataRow("<p>Sow <b>beans</b> now</p>", true, DisplayName = "One paragraph")]
    [DataRow("<p><b>Rows</b><br>Beds</p>", true, DisplayName = "One paragraph with a line break")]
    [DataRow("<h2>Planting</h2>", false, DisplayName = "Heading")]
    [DataRow("<p><b>Rows</b></p><p>Beds</p>", false, DisplayName = "Two paragraphs")]
    [DataRow("<ul><li><b>Beans</b></li></ul>", false, DisplayName = "List")]
    public void ToMarkdown_FormattedHtml_TellsWhetherInline(string html, bool expected)
    {
        // Arrange (Given)
        HtmlConverter converter = new HtmlConverter();

        // Act (When)
        PastedMarkdown? markdown = converter.ToMarkdown(new PastedHtml(html));

        // Assert (Then)
        Assert.AreEqual(
            expected,
            markdown?.IsInline,
            "Only one paragraph should go in at the cursor as it is.");
    }

    /// <summary>
    /// Unit test to verify that HTML with no formatting gives no Markdown, so the paste's plain text is used.
    /// </summary>
    /// <param name="html">The pasted HTML.</param>
    [TestMethod]
    [DataRow("<div style=\"color:#555\"><span>Rows of beans</span></div>", DisplayName = "Colored text")]
    [DataRow(
        "<div style=\"color:#ccc;white-space: pre;\"><div><b>const</b> rows = 3;</div></div>",
        DisplayName = "A copy from a code editor")]
    [DataRow("<p><span style=\"font-weight:400\">Rows</span></p>", DisplayName = "Normal weight")]
    public void ToMarkdown_UnformattedHtml_ReturnsNull(string html)
    {
        // Arrange (Given)
        HtmlConverter converter = new HtmlConverter();

        // Act (When)
        PastedMarkdown? markdown = converter.ToMarkdown(new PastedHtml(html));

        // Assert (Then)
        Assert.IsNull(
            markdown,
            "HTML with no formatting should leave the paste to its plain text.");
    }

    #endregion Public Methods
}
