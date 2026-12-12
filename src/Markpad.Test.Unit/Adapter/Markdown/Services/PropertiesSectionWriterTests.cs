namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using Markdig;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying that <see cref="PropertiesSectionWriter"/> draws each property by its type, as
/// Obsidian does. The golden fixtures <c>front-matter</c> and <c>front-matter-toml</c> cover the whole table.
/// </summary>
[TestClass]
public sealed class PropertiesSectionWriterTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that <c>true</c> is drawn as a ticked, read-only checkbox in a row marked as a checkbox.
    /// </summary>
    [TestMethod]
    public void Write_TrueValue_DrawsTickedCheckbox()
    {
        // Arrange (Given)
        CodeBlock block = FrontMatter("---\npublished: true\n---\n");

        // Act (When)
        PropertiesSection section = PropertiesSectionWriter.Write(block);

        // Assert (Then)
        const string Expected = "<tr data-property-kind=\"checkbox\">\n<th>published</th>\n"
            + "<td><input type=\"checkbox\" checked=\"\" disabled=\"\"></td>";
        StringAssert.Contains(
            section.Html.Value,
            Expected,
            "True should be a ticked checkbox that cannot be changed.");
    }

    /// <summary>
    /// Unit test to verify that a value with nothing in it and an empty list both show the word Empty, as Obsidian
    /// shows them, rather than a blank cell.
    /// </summary>
    /// <param name="value">The value, as written after the key.</param>
    [TestMethod]
    [DataRow("")]
    [DataRow("[]")]
    public void Write_NothingInValue_DrawsEmpty(string value)
    {
        // Arrange (Given)
        CodeBlock block = FrontMatter("---\nsummary: " + value + "\n---\n");

        // Act (When)
        PropertiesSection section = PropertiesSectionWriter.Write(block);

        // Assert (Then)
        StringAssert.Contains(
            section.Html.Value,
            "<td><span class=\"markdown-properties-empty\">Empty</span></td>",
            "A property with nothing in it should say Empty.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Parses a document and finds its front matter block.
    /// </summary>
    /// <param name="markdown">The document.</param>
    /// <returns>The front matter block.</returns>
    private static CodeBlock FrontMatter(string markdown)
    {
        MarkdownPipeline pipeline = new MarkdownPipelineBuilder().UseYamlFrontMatter().Build();
        MarkdownDocument document = Markdown.Parse(markdown, pipeline);
        CodeBlock? block = FrontMatterBlocks.Find(document);
        Assert.IsNotNull(
            block,
            "The document should have front matter.");
        return block;
    }

    #endregion Private Methods
}
