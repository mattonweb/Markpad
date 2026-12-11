namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="LivePreviewMapper"/> class.
/// </summary>
[TestClass]
public sealed class LivePreviewMapperTests
{
    /// <summary>
    /// The adapter's services, over the invented vault the fixtures name.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The mapper under test.
    /// </summary>
    private ILivePreviewMapper? _mapper;

    /// <summary>
    /// Registers the adapter before each test, as the application does.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._provider = MarkdownAdapterTestHost.CreateProvider(MarkdownAdapterTestHost.CreateGarden());
        this._mapper = this._provider.GetRequiredService<ILivePreviewMapper>();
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
    /// Unit test to verify that each rendering fixture maps exactly as its reviewed golden file says, so any change in
    /// Markdig, the pipeline or the mapper shows up as a diff.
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
    public void Map_RenderingFixture_MatchesGoldenMap(string name)
    {
        // Arrange (Given)
        string text = FixtureFiles.ReadText("Rendering", name + ".md");
        string expected = FixtureFiles.ReadText("Rendering", name + ".livepreview.json");

        // Act (When)
        LivePreviewMap map = this.MapWhole(text);

        // Assert (Then)
        Assert.AreEqual(
            RenderOutcome.Rendered,
            map.Outcome,
            $"Fixture '{name}' should map.");
        Assert.AreEqual(
            expected.TrimEnd(),
            LivePreviewGolden.Write(map, text).TrimEnd(),
            $"Fixture '{name}' should map as its golden file '{name}.livepreview.json'.");
    }

    /// <summary>
    /// Unit test to verify that every table, diagram, math block and code block in Read mode has a block widget in
    /// Live Preview, so the two show the same blocks (PRD LIVE-6).
    /// </summary>
    /// <param name="name">The fixture's name, without its extension.</param>
    /// <param name="marker">What starts each such block in Read mode's HTML.</param>
    [TestMethod]
    [DataRow("tables", "<table")]
    [DataRow("code", "<pre")]
    [DataRow("math", "<div class=\"math\"")]
    public void Map_RenderingFixture_HasABlockWidgetForEveryBlockReadModeDraws(string name, string marker)
    {
        // Arrange (Given)
        string text = FixtureFiles.ReadText("Rendering", name + ".md");
        string html = FixtureFiles.ReadText("Rendering", name + ".html");
        int expected = CountOf(html, marker);

        // Act (When)
        LivePreviewMap map = this.MapWhole(text);

        // Assert (Then)
        int actual = map.Entries.OfType<LivePreviewWidget>()
            .Count(widget => widget.Placement == WidgetPlacement.Block
                && widget.Html.Value.Contains(marker, StringComparison.Ordinal));
        Assert.AreEqual(
            expected,
            actual,
            $"Fixture '{name}' should have one block widget for each '{marker}' in Read mode.");
    }

    /// <summary>
    /// Unit test to verify that a fence never closed, which runs to the end of the text, is one block widget over all
    /// its lines, as Read mode draws it, and leaves none of its text showing after the widget.
    /// </summary>
    /// <param name="fence">The text from the fence's opening line to the end.</param>
    /// <param name="marker">What the widget's HTML holds.</param>
    [TestMethod]
    [DataRow("~~~tildes\nFenced with tildes.\n```\nBackticks do not close it.", "Backticks do not close it.")]
    [DataRow("~~~tildes\r\nFenced with tildes.\r\n```\r\nLast line.\r\n", "Last line.")]
    [DataRow("```js", "<pre")]
    [DataRow("```js\nlet bed = 1;\n\n", "let bed = 1;")]
    [DataRow("$$\nx^2\n", "x^2")]
    public void Map_UnclosedFenceAtTheEnd_CoversToTheEnd(string fence, string marker)
    {
        // Arrange (Given)
        string text = "Before the fence.\n\n" + fence;
        int start = text.IndexOf(fence, StringComparison.Ordinal);

        // Act (When)
        LivePreviewMap map = this.MapWhole(text);

        // Assert (Then)
        LivePreviewWidget widget = map.Entries.OfType<LivePreviewWidget>().Single();
        Assert.AreEqual(
            start,
            widget.Range.From.Value,
            "The widget should start at the fence's opening line.");
        Assert.IsTrue(
            string.IsNullOrWhiteSpace(text[widget.Range.To.Value..]),
            "The widget should cover the fence's text to the end, leaving none of it showing.");
        StringAssert.Contains(widget.Html.Value, marker, "The widget should show the fence's content.");
    }

    /// <summary>
    /// Unit test to verify that a fence never closed inside a quote ends with the quote, and that two such fences
    /// that start alike each show their own content rather than sharing one widget.
    /// </summary>
    [TestMethod]
    public void Map_UnclosedFencesInQuotes_EachEndWithTheirQuote()
    {
        // Arrange (Given)
        const string First = "> ```json\n> {\"bed\": 1}";
        const string Second = "> ```json\n> {\"bed\": 2}";
        string text = First + "\n\nBetween.\n\n" + Second + "\n\nAfter.";

        // Act (When)
        LivePreviewMap map = this.MapWhole(text);

        // Assert (Then)
        LivePreviewWidget[] widgets = map.Entries.OfType<LivePreviewWidget>().ToArray();
        Assert.HasCount(2, widgets, "Each quote's fence should be one widget.");
        Assert.AreEqual(
            "```json\n> {\"bed\": 1}",
            text[widgets[0].Range.From.Value..widgets[0].Range.To.Value],
            "The first fence should end with its quote.");
        StringAssert.Contains(widgets[0].Html.Value, "1}", "The first widget should show its own content.");
        StringAssert.Contains(widgets[1].Html.Value, "2}", "The second widget should show its own content.");
    }

    /// <summary>
    /// Unit test to verify that a long document maps only the blocks near the view: the visible range and two screens
    /// either side.
    /// </summary>
    [TestMethod]
    public void Map_LongDocument_MapsOnlyBlocksNearTheView()
    {
        // Arrange (Given)
        string text = string.Concat(Enumerable.Range(0, 1000).Select(static n => $"Row {n:D4} is **dug**.\n\n"));
        int line = "Row 0000 is **dug**.\n\n".Length;
        SourceRange visible = Range(500 * line, 510 * line);

        // Act (When)
        LivePreviewMap map = this._mapper!.Map(
            new MarkdownSource(text),
            MarkdownAdapterTestHost.Location,
            visible,
            MarkdownAdapterTestHost.Options);

        // Assert (Then)
        Assert.AreEqual(
            Range(480 * line, 530 * line),
            map.Covered,
            "The map should cover the visible range and two screens either side.");
        Assert.IsTrue(
            map.Entries.All(entry => entry.Range.To.Value > map.Covered.From.Value
                && entry.Range.From.Value < map.Covered.To.Value),
            "No entry should lie outside the covered range.");
        Assert.AreEqual(
            50 * 3,
            map.Entries.Length,
            "Each paragraph that overlaps the covered range should give a style and two hidden delimiters.");
    }

    /// <summary>
    /// Unit test to verify that a visible range past the end of the text, as from a view of a longer version, is
    /// clamped to the text.
    /// </summary>
    [TestMethod]
    public void Map_VisibleRangePastTheEnd_CoversTheText()
    {
        // Arrange (Given)
        const string Text = "Short **note**.";

        // Act (When)
        LivePreviewMap map = this._mapper!.Map(
            new MarkdownSource(Text),
            MarkdownAdapterTestHost.Location,
            Range(500, 900),
            MarkdownAdapterTestHost.Options);

        // Assert (Then)
        Assert.AreEqual(
            Range(Text.Length - 2, Text.Length),
            map.Covered,
            "The covered range should be clamped to the text.");
        Assert.AreEqual(
            3,
            map.Entries.Length,
            "The paragraph at the end should still be mapped.");
    }

    /// <summary>
    /// Unit test to verify that a link's address in Live Preview is the address Read mode's HTML carries, so a
    /// Ctrl+click follows the same link a click in Read mode does (PRD LIVE-4).
    /// </summary>
    /// <param name="markdown">A paragraph holding one link.</param>
    [TestMethod]
    [DataRow("[guide](guide.md)")]
    [DataRow("[notes](my%20notes/plan.md)")]
    [DataRow("[seeds](<seed list.md>)")]
    [DataRow("[catalog](https://example.com/seeds?kind=bean&sort=name)")]
    [DataRow("<https://example.com/rota>")]
    [DataRow("Visit www.example.com today.")]
    public void Map_Link_CarriesTheAddressReadModeResolves(string markdown)
    {
        // Arrange (Given)
        MarkdownSource source = new MarkdownSource(markdown);
        IMarkdownRenderer renderer = this._provider!.GetRequiredService<IMarkdownRenderer>();
        RenderedDocument rendered = renderer.Render(
            source,
            MarkdownAdapterTestHost.Location,
            MarkdownAdapterTestHost.Options);

        // Act (When)
        LivePreviewMap map = this.MapWhole(markdown);

        // Assert (Then)
        LivePreviewStyle link = map.Entries.OfType<LivePreviewStyle>()
            .Single(style => style.Kind == LivePreviewStyleKind.Link);
        Assert.AreEqual(
            rendered.Links.Single().Address,
            link.Address,
            "The link's address should be the one Read mode's HTML carries.");
        Assert.AreEqual(
            rendered.Links.Single(),
            map.Links.Single(),
            "The map should resolve the link as Read mode does.");
    }

    /// <summary>
    /// Unit test to verify that an image widget names a token the image reader opens, so Live Preview images load the
    /// way Read mode's do.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Map_ImageWidget_ImageReaderOpensItsToken()
    {
        // Arrange (Given)
        IImageReader reader = this._provider!.GetRequiredService<IImageReader>();

        // Act (When)
        LivePreviewMap map = this.MapWhole("A bed: ![Raised bed](images/raised-bed.png)");

        // Assert (Then)
        LivePreviewWidget widget = map.Entries.OfType<LivePreviewWidget>().Single();
        Assert.AreEqual(
            WidgetPlacement.Inline,
            widget.Placement,
            "An image in a paragraph should sit in its line.");
        ImageToken token = widget.Images.Single().Token!.Value;
        StringAssert.Contains(
            widget.Html.Value,
            token.Value,
            "The widget should show the image at its token's address.");
        ImageContent? content = await reader.OpenAsync(token).ConfigureAwait(false);
        Assert.IsNotNull(
            content,
            "The image reader should open the token the map issued.");
        await content.Content.DisposeAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Unit test to verify that the map carries the whole document's outline, so the outline panel follows edits in
    /// Live Preview.
    /// </summary>
    [TestMethod]
    public void Map_Headings_ReturnsTheWholeOutline()
    {
        // Arrange (Given)
        string text = "# Plan\n\n" + string.Concat(Enumerable.Repeat("Dig.\n\n", 500)) + "## Harvest\n";

        // Act (When)
        LivePreviewMap map = this._mapper!.Map(
            new MarkdownSource(text),
            null,
            Range(0, 10),
            MarkdownAdapterTestHost.Options);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "Plan", "Harvest" },
            map.Outline.Select(static heading => heading.Text.Value).ToArray(),
            "The outline should list every heading, mapped or not.");
    }

    /// <summary>
    /// Unit test to verify that text nested deeper than Markdig allows gives an empty map that says why: quotes,
    /// which Markdig refuses to parse, and emphasis, which it parses and Read mode refuses to write.
    /// </summary>
    /// <param name="mark">The character repeated twenty thousand times on each side.</param>
    /// <param name="middle">The text between the opening marks and the closing ones.</param>
    /// <param name="closes">Whether the marks repeat after the text.</param>
    [TestMethod]
    [DataRow('>', " deep", false)]
    [DataRow('*', "deep", true)]
    public void Map_NestedTwentyThousandDeep_ReturnsNestedTooDeeply(char mark, string middle, bool closes)
    {
        // Arrange (Given)
        string deep = new string(mark, 20000) + middle + (closes ? new string(mark, 20000) : string.Empty);

        // Act (When)
        LivePreviewMap map = this.MapWhole(deep);

        // Assert (Then)
        Assert.AreEqual(
            RenderOutcome.NestedTooDeeply,
            map.Outcome,
            "Text Markdig refuses should say so.");
        Assert.IsEmpty(
            map.Entries,
            "A refused text should have no entries.");
    }

    /// <summary>
    /// Unit test to verify that a default source, which has no text, is refused.
    /// </summary>
    [TestMethod]
    public void Map_DefaultSource_ThrowsArgumentException()
    {
        // Arrange (Given)
        MarkdownSource source = default;
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            this._mapper!.Map(source, null, Range(0, 0), MarkdownAdapterTestHost.Options);
        }
        catch (ArgumentException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            "A source with no text should be refused.");
    }

    /// <summary>
    /// Unit test to verify that a range cannot end before it starts.
    /// </summary>
    [TestMethod]
    public void SourceRange_EndBeforeStart_ThrowsArgumentOutOfRangeException()
    {
        // Arrange (Given)
        bool exceptionThrown = false;

        // Act (When)
        try
        {
            _ = Range(5, 4);
        }
        catch (ArgumentOutOfRangeException)
        {
            exceptionThrown = true;
        }

        // Assert (Then)
        Assert.IsTrue(
            exceptionThrown,
            "A range that ends before it starts should be refused.");
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Makes a range.
    /// </summary>
    /// <param name="from">Where it starts.</param>
    /// <param name="to">Where it ends.</param>
    /// <returns>The range.</returns>
    private static SourceRange Range(int from, int to)
    {
        return new SourceRange(new SourceOffset(from), new SourceOffset(to));
    }

    /// <summary>
    /// Counts how often a marker appears in a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="marker">The marker.</param>
    /// <returns>The count.</returns>
    private static int CountOf(string text, string marker)
    {
        int count = 0;
        for (int at = text.IndexOf(marker, StringComparison.Ordinal);
            at >= 0;
            at = text.IndexOf(marker, at + 1, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    /// <summary>
    /// Maps a whole text, with all of it in view.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The map.</returns>
    private LivePreviewMap MapWhole(string text)
    {
        return this._mapper!.Map(
            new MarkdownSource(text),
            MarkdownAdapterTestHost.Location,
            Range(0, text.Length),
            MarkdownAdapterTestHost.Options);
    }

    #endregion
}
