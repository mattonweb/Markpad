namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Abstractions.TestingHelpers;
using System.Text;
using System.Text.RegularExpressions;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="MarkdownRenderer"/> class.
/// </summary>
[TestClass]
public sealed class MarkdownRendererTests
{
    /// <summary>
    /// Patterns that must not appear in any rendered body: elements that run code, submit data, restyle, redirect
    /// or embed markup; inputs other than task-list checkboxes; event-handler attributes; addresses that run script
    /// or embed content, also as any candidate of a srcset; and inline styles.
    /// </summary>
    private static readonly string[] ActiveContentPatterns =
    [
        @"(?i)<\s*(script|noscript|iframe|frame|frameset|object|embed|applet|form|textarea|select|button)\b",
        @"(?i)<\s*(style|link|meta|base|svg|math)\b",
        @"(?i)<\s*input(?![^>]*type=""checkbox"")",
        @"(?i)\son[a-z]+\s*=",
        @"(?i)(href|src|cite|action|formaction|xlink:href)\s*=\s*""\s*(javascript|vbscript|data):",
        @"(?i)srcset\s*=\s*""[^""]*(javascript|vbscript|data):",
        @"(?i)\sstyle\s*=",
    ];

    /// <summary>
    /// The adapter's services, over the invented vault the fixtures name.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The renderer under test.
    /// </summary>
    private IMarkdownRenderer? _renderer;

    /// <summary>
    /// Registers the adapter before each test, as the application does.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._provider = MarkdownAdapterTestHost.CreateProvider(MarkdownAdapterTestHost.CreateGarden());
        this._renderer = this._provider.GetRequiredService<IMarkdownRenderer>();
    }

    /// <summary>
    /// Disposes the adapter's services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that each GitHub feature renders exactly as its reviewed golden HTML file says, so any
    /// change in Markdig, the pipeline or the sanitizer shows up as a diff.
    /// </summary>
    /// <param name="name">The fixture's name, without its extension.</param>
    [TestMethod]
    [DataRow("alerts")]
    [DataRow("code")]
    [DataRow("emphasis")]
    [DataRow("footnotes")]
    [DataRow("front-matter")]
    [DataRow("front-matter-invalid")]
    [DataRow("front-matter-toml")]
    [DataRow("front-matter-toml-invalid")]
    [DataRow("headings")]
    [DataRow("links-and-images")]
    [DataRow("lists")]
    [DataRow("math")]
    [DataRow("raw-html")]
    [DataRow("tables")]
    [DataRow("wikilinks")]
    [DataRow("embeds")]
    [DataRow("callouts")]
    [DataRow("comments")]
    [DataRow("tags")]
    [DataRow("block-references")]
    public void Render_RenderingFixture_MatchesGoldenHtml(string name)
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource(FixtureFiles.ReadText("Rendering", name + ".md"));
        string expected = FixtureFiles.ReadText("Rendering", name + ".html");

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        Assert.AreEqual(
            RenderOutcome.Rendered,
            document.Outcome,
            $"Fixture '{name}' should render.");
        Assert.AreEqual(
            expected.TrimEnd(),
            document.Body.Value.TrimEnd(),
            $"Fixture '{name}' should render as its golden file '{name}.html'.");
    }

    /// <summary>
    /// Unit test to verify that hostile documents lose every element, attribute and address that could run script,
    /// submit data or restyle the page, whether written as Markdown or as raw HTML.
    /// </summary>
    /// <param name="name">The fixture's name, without its extension.</param>
    [TestMethod]
    [DataRow("event-attributes")]
    [DataRow("forms")]
    [DataRow("frames-and-objects")]
    [DataRow("meta-and-base")]
    [DataRow("script-links")]
    [DataRow("script-tags")]
    [DataRow("styles")]
    [DataRow("svg-and-math")]
    public void Render_HostileFixture_LeavesNoActiveContent(string name)
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource(FixtureFiles.ReadText("Sanitizing", name + ".md"));

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        foreach (string pattern in ActiveContentPatterns)
        {
            StringAssert.DoesNotMatch(
                document.Body.Value,
                new Regex(pattern),
                $"Fixture '{name}' should keep nothing matching {pattern}.");
        }
    }

    /// <summary>
    /// Unit test to verify that the outline lists every heading, ATX and setext, with its level, plain text, the
    /// GitHub anchor the HTML carries (numbered when repeated), and where it starts in the text.
    /// </summary>
    [TestMethod]
    public void Render_Headings_ReturnsOutlineInDocumentOrder()
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource(FixtureFiles.ReadText("Rendering", "headings.md"));

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        Assert.HasCount(
            6,
            document.Outline,
            "Every heading should be in the outline.");
        AssertHeading(document.Outline[0], 1, "Garden Planner", "garden-planner", 0);
        AssertHeading(document.Outline[1], 2, "Beds and paths", "beds-and-paths", 51);
        AssertHeading(document.Outline[2], 2, "Seeds to order", "seeds-to-order", 95);
        AssertHeading(document.Outline[3], 3, "The compost bin", "the-compost-bin", 126);
        AssertHeading(document.Outline[4], 2, "Beds and paths", "beds-and-paths-1", 149);
        AssertHeading(document.Outline[5], 4, "Watering schedule & tools!", "watering-schedule--tools", 170);
    }

    /// <summary>
    /// Unit test to verify that front matter becomes properties in document order: a scalar as one value, a list as
    /// one value per item, and a nested mapping as its source text.
    /// </summary>
    [TestMethod]
    public void Render_FrontMatter_ReturnsPropertiesInDocumentOrder()
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource(FixtureFiles.ReadText("Rendering", "front-matter.md"));

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        Assert.HasCount(
            4,
            document.Properties,
            "Every top-level key should be a property.");
        Assert.AreEqual(
            "title",
            document.Properties[0].Name.Value,
            "The first property should be the first key.");
        CollectionAssert.AreEqual(
            new[] { new PropertyValue("vegetables"), new PropertyValue("raised-beds") },
            document.Properties[1].Values,
            "A list should give one value per item.");
        Assert.AreEqual(
            "name: Sample Gardener\n  plot: 12",
            document.Properties[3].Values[0].Value,
            "A nested mapping should be kept as its source text.");
    }

    /// <summary>
    /// Unit test to verify that front matter which is not valid YAML gives no properties, while the rest of the
    /// document still renders.
    /// </summary>
    [TestMethod]
    public void Render_InvalidFrontMatter_ReturnsNoPropertiesAndStillRenders()
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource(FixtureFiles.ReadText("Rendering", "front-matter-invalid.md"));

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        Assert.IsEmpty(
            document.Properties,
            "Invalid front matter should give no properties.");
        Assert.HasCount(
            1,
            document.Outline,
            "The body after invalid front matter should still render.");
    }

    /// <summary>
    /// Unit test to verify that every top-level block is marked with the offset where it starts, so the page can
    /// map between the rendered view and the editor.
    /// </summary>
    [TestMethod]
    public void Render_TopLevelBlocks_CarryTheirSourceOffsets()
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource("# Title\n\nA paragraph.\n\n- one\n- two\n\n> quoted\n");

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        StringAssert.Contains(
            document.Body.Value,
            "<h1 id=\"title\" data-source-from=\"0\">",
            "The heading should start at offset 0.");
        StringAssert.Contains(
            document.Body.Value,
            "<p data-source-from=\"9\">",
            "The paragraph should start at offset 9.");
        StringAssert.Contains(
            document.Body.Value,
            "<ul data-source-from=\"23\">",
            "The list should start at offset 23.");
        StringAssert.Contains(
            document.Body.Value,
            "<blockquote data-source-from=\"36\">",
            "The quote should start at offset 36.");
    }

    /// <summary>
    /// Unit test to verify that text nesting deeper than Markdig's parser allows gives an empty document that says
    /// why, rather than an exception.
    /// </summary>
    [TestMethod]
    public void Render_QuotesNestedTwentyThousandDeep_ReturnsNestedTooDeeply()
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource(new string('>', 20000) + " deep");

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        AssertNestedTooDeeply(document);
    }

    /// <summary>
    /// Unit test to verify that inlines nesting deeper than Markdig's HTML writer allows also give an empty document
    /// that says why. Markdig parses this text but refuses to write it.
    /// </summary>
    [TestMethod]
    public void Render_EmphasisNestedTwentyThousandDeep_ReturnsNestedTooDeeply()
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource(new string('*', 20000) + "deep" + new string('*', 20000));

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        AssertNestedTooDeeply(document);
    }

    /// <summary>
    /// Unit test to verify that front matter nested twenty thousand levels deep renders. YamlDotNet's document model
    /// overflows the stack on this text, which would end the process.
    /// </summary>
    [TestMethod]
    public void Render_FrontMatterNestedTwentyThousandDeep_RendersItAsSource()
    {
        // Arrange (Given)
        string inner = new string('[', 19999) + new string(']', 19999);
        MarkdownSource source = new MarkdownSource("---\ndeep: [" + inner + "]\n---\nBody\n");

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        Assert.HasCount(
            1,
            document.Properties,
            "The deep property should be read.");
        Assert.AreEqual(
            inner,
            document.Properties[0].Values[0].Value,
            "The outer list's one item, itself a deep list, should be kept as its source text.");
    }

    /// <summary>
    /// Unit test to verify that a default source, which has no text, is refused.
    /// </summary>
    [TestMethod]
    public void Render_DefaultSource_ThrowsArgumentException()
    {
        // Arrange (Given)
        MarkdownSource source = default;
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            this.Render(source);
        }
        catch (ArgumentException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            "Render should throw ArgumentException for a source with no text.");
    }

    /// <summary>
    /// Unit test to verify that a 100 KB document renders without a pathological regression, such as work that grows
    /// with the square of the document. It is not a speed target: the fastest of five runs took 135 to 175 ms on a
    /// developer laptop and 341 ms on a shared GitHub runner (2026-12-09), so the ceiling sits well above both and a
    /// busy runner cannot fail the build, while a regression of that kind still does.
    /// </summary>
    [TestMethod]
    public void Render_HundredKilobyteDocument_RendersWithinBudget()
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource(BuildDocument(100 * 1024));
        this.Render(source);
        TimeSpan fastest = TimeSpan.MaxValue;

        // Act (When)
        for (int run = 0; run < 5; run++)
        {
            long start = Stopwatch.GetTimestamp();
            this.Render(source);
            TimeSpan elapsed = Stopwatch.GetElapsedTime(start);
            fastest = elapsed < fastest ? elapsed : fastest;
        }

        // Assert (Then)
        Assert.IsLessThan(
            TimeSpan.FromSeconds(1),
            fastest,
            $"A 100 KB document took {fastest.TotalMilliseconds} ms at best over five runs; the ceiling is 1 second.");
    }

    /// <summary>
    /// Unit test to verify that each block an identifier names is listed with its anchor and where it starts: a list
    /// item's start for an identifier in a list item, and that a caret elsewhere names nothing.
    /// </summary>
    [TestMethod]
    public void Render_BlockIdentifiers_ListsAnchoredBlocks()
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource("# Beds\n\n- Bed A holds beans ^bed-a\n- Bed B\n\nWater at dusk ^dusk\n\n2^3\n");

        // Act (When)
        RenderedDocument document = this.Render(source);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[]
            {
                new AnchoredBlock { Anchor = new HeadingAnchor("^bed-a"), Position = new SourceOffset(8) },
                new AnchoredBlock { Anchor = new HeadingAnchor("^dusk"), Position = new SourceOffset(44) },
            },
            document.Blocks,
            "Each named block should be listed with its anchor and start.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Checks one outline entry.
    /// </summary>
    /// <param name="heading">The entry.</param>
    /// <param name="level">The expected level.</param>
    /// <param name="text">The expected plain text.</param>
    /// <param name="anchor">The expected anchor.</param>
    /// <param name="position">The expected start offset.</param>
    private static void AssertHeading(OutlineHeading heading, int level, string text, string anchor, int position)
    {
        OutlineHeading expected = new OutlineHeading
        {
            Level = new HeadingLevel(level),
            Text = new HeadingText(text),
            Anchor = new HeadingAnchor(anchor),
            Position = new SourceOffset(position),
        };
        Assert.AreEqual(
            expected,
            heading,
            $"The heading '{text}' should have the expected level, text, anchor and position.");
    }

    /// <summary>
    /// Checks that a document was refused for nesting, with nothing in it.
    /// </summary>
    /// <param name="document">The rendered document.</param>
    private static void AssertNestedTooDeeply(RenderedDocument document)
    {
        Assert.AreEqual(
            RenderOutcome.NestedTooDeeply,
            document.Outcome,
            "The outcome should say the text nests too deeply.");
        Assert.AreEqual(
            string.Empty,
            document.Body.Value,
            "The body should be empty.");
        Assert.IsEmpty(
            document.Outline,
            "The outline should be empty.");
    }

    /// <summary>
    /// Builds a document of at least the given length from the rendering fixtures, so it has every kind of block.
    /// </summary>
    /// <param name="length">The least number of characters.</param>
    /// <returns>The document's text.</returns>
    private static string BuildDocument(int length)
    {
        string[] fixtures = FixtureFiles.List("Rendering", "*.md");
        StringBuilder text = new StringBuilder();
        int index = 0;
        while (text.Length < length)
        {
            text.Append(FixtureFiles.ReadText("Rendering", fixtures[index % fixtures.Length]));
            text.Append('\n');
            index++;
        }

        return text.ToString();
    }

    /// <summary>
    /// Renders a source as the invented garden-notes document, with the application's options.
    /// </summary>
    /// <param name="source">The text.</param>
    /// <returns>The rendered document.</returns>
    private RenderedDocument Render(MarkdownSource source)
    {
        return this._renderer!.Render(source, MarkdownAdapterTestHost.Location, MarkdownAdapterTestHost.Options);
    }

    #endregion Private Methods
}
