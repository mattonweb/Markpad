namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Services;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="LinkPreviewer"/> answers the page when the pointer rests on a
/// link, against invented garden notes, a renderer that echoes what it is given, and a page that records the answers.
/// </summary>
[TestClass]
public sealed class LinkPreviewerTests
{
    /// <summary>
    /// The invented note the links lead to.
    /// </summary>
    private const string SeedsPath = @"C:\garden\notes\Seed list.md";

    /// <summary>
    /// The invented note the seed list links to.
    /// </summary>
    private const string BedsPath = @"C:\garden\notes\Beds.md";

    /// <summary>
    /// The invented note the shown tab holds, with an unsaved change.
    /// </summary>
    private const string PlantingPath = @"C:\garden\notes\Planting.md";

    /// <summary>
    /// The shown tab, which a link to one of its own headings previews.
    /// </summary>
    private static readonly TabId ShownTab = new TabId(Guid.Parse("6f1c2b6e-5f3a-4b7e-9d2a-1c8e4f0a7b31"));

    /// <summary>
    /// The shown tab's links: a note, a note's heading, a web page, a missing note and one of its own headings.
    /// </summary>
    private static readonly DocumentLink[] Links =
    [
        new DocumentLink
        {
            Address = new LinkAddress("Seed%20list.md"),
            Kind = LinkKind.Document,
            Path = new FilePath(SeedsPath),
        },
        new DocumentLink
        {
            Address = new LinkAddress("Seed%20list.md#beans"),
            Kind = LinkKind.Document,
            Path = new FilePath(SeedsPath),
            Anchor = new HeadingAnchor("beans"),
        },
        new DocumentLink { Address = new LinkAddress("https://example.org/"), Kind = LinkKind.Web },
        new DocumentLink { Address = new LinkAddress("Frost.md"), Kind = LinkKind.Unresolved },
        new DocumentLink { Address = new LinkAddress("#first%20frost"), Kind = LinkKind.Anchor },
    ];

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a link to a note gets the note rendered from its own location, with its name and the
    /// heading the link names.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task AnswerAsync_LinkToHeading_PreviewsTheNote()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        EchoRenderer renderer = new EchoRenderer();
        LinkPreviewer previewer = Create(page, renderer);

        // Act (When)
        await previewer.AnswerAsync(Request("Seed%20list.md#beans", 7));

        // Assert (Then)
        (PreviewRequest request, LinkPreview? preview) = page.Previews[0];
        Assert.AreEqual(7, request.Value, "The answer should carry the request's number.");
        Assert.AreEqual("Seed list", preview?.Title, "The preview should name the note.");
        Assert.AreEqual("beans", preview?.Anchor?.Value, "The preview should scroll to the heading.");
        Assert.AreEqual("<p># Seeds</p>", preview?.Body.Value, "The preview should hold the note rendered.");
        Assert.AreEqual(SeedsPath, renderer.Locations[0]?.Value, "The note should render from its own folder.");
    }

    /// <summary>
    /// Unit test to verify that a link to a web page, a missing note, or an address the render did not list gets an
    /// answer with no preview, so the page shows none.
    /// </summary>
    /// <param name="address">The link's address.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow("https://example.org/")]
    [DataRow("Frost.md")]
    [DataRow("Compost.md")]
    public async Task AnswerAsync_NotANote_AnswersNone(string address)
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        LinkPreviewer previewer = Create(page, new EchoRenderer());

        // Act (When)
        await previewer.AnswerAsync(Request(address, 3));

        // Assert (Then)
        Assert.HasCount(1, page.Previews, "The page should always get an answer.");
        Assert.IsNull(page.Previews[0].Preview, "Only a link to a note should have a preview.");
    }

    /// <summary>
    /// Unit test to verify that a link clicked in the newest preview is found among the linked note's links, as its
    /// render resolved them, with an anchor alone leading to that place in the linked note.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task LinksFor_LinkInPreview_GivesTheNotesLinks()
    {
        // Arrange (Given)
        DocumentLink beds = new DocumentLink
        {
            Address = new LinkAddress("Beds.md"),
            Kind = LinkKind.Document,
            Path = new FilePath(BedsPath),
        };
        DocumentLink beans = new DocumentLink
        {
            Address = new LinkAddress("#beans%20and%20peas"),
            Kind = LinkKind.Anchor,
        };
        EchoRenderer renderer = new EchoRenderer { Found = [beds, beans] };
        LinkPreviewer previewer = Create(new RecordingPage(), renderer);
        await previewer.AnswerAsync(Request("Seed%20list.md", 7));

        // Act (When)
        DocumentLink[] links = previewer.LinksFor(Click("Beds.md", 7));

        // Assert (Then)
        Assert.HasCount(2, links, "The preview's links should be the linked note's.");
        Assert.AreEqual(beds, links[0], "A link to another note should be kept as the note resolved it.");
        DocumentLink intoNote = new DocumentLink
        {
            Address = beans.Address,
            Kind = LinkKind.Document,
            Path = new FilePath(SeedsPath),
            Anchor = new HeadingAnchor("beans and peas"),
        };
        Assert.AreEqual(
            intoNote,
            links[1],
            "An anchor should lead to its place in the linked note.");
    }

    /// <summary>
    /// Unit test to verify that a link clicked in the document is found among the shown tab's links, whatever was
    /// previewed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task LinksFor_LinkInDocument_GivesTheShownTabsLinks()
    {
        // Arrange (Given)
        LinkPreviewer previewer = Create(new RecordingPage(), new EchoRenderer());
        await previewer.AnswerAsync(Request("Seed%20list.md", 7));

        // Act (When)
        DocumentLink[] links = previewer.LinksFor(Click("Seed%20list.md", null));

        // Assert (Then)
        Assert.AreSame(Links, links, "A link in the document should be found among the shown tab's links.");
    }

    /// <summary>
    /// Unit test to verify that a link to a heading of the shown tab gets the tab rendered as it stands, from its own
    /// location, named as its tab is and scrolled to the heading.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task AnswerAsync_AnchorInShownTab_PreviewsTheTab()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        EchoRenderer renderer = new EchoRenderer();
        LinkPreviewer previewer = Create(page, renderer);

        // Act (When)
        await previewer.AnswerAsync(Request("#first%20frost", 4));

        // Assert (Then)
        LinkPreview? preview = page.Previews[0].Preview;
        Assert.AreEqual("Planting", preview?.Title, "The preview should name the shown tab.");
        Assert.AreEqual("first frost", preview?.Anchor?.Value, "The preview should scroll to the heading.");
        Assert.AreEqual("<p># Planting</p>", preview?.Body.Value, "The preview should hold the tab's text rendered.");
        Assert.AreEqual(PlantingPath, renderer.Locations[0]?.Value, "The tab should render from its own folder.");
    }

    /// <summary>
    /// Unit test to verify that a link to a heading of a tab no longer shown gets no preview.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task AnswerAsync_AnchorInOtherTab_AnswersNone()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        LinkPreviewer previewer = Create(page, new EchoRenderer());
        LinkPreviewRequested request = new LinkPreviewRequested
        {
            Tab = new TabId(Guid.Parse("0b7d3e51-2a64-4c1f-8e93-5d2f6a8c4b17")),
            Address = new LinkAddress("#first%20frost"),
            Request = new PreviewRequest(4),
        };

        // Act (When)
        await previewer.AnswerAsync(request);

        // Assert (Then)
        Assert.IsNull(page.Previews[0].Preview, "Only the shown tab's heading should have a preview.");
    }

    /// <summary>
    /// Unit test to verify that a link in a preview gets a preview of its own, found among the links of the note the
    /// preview shows, even after a later preview.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task AnswerAsync_LinkInPreview_PreviewsAsThatNoteResolvesIt()
    {
        // Arrange (Given)
        DocumentLink seeds = new DocumentLink
        {
            Address = new LinkAddress("Seeds"),
            Kind = LinkKind.Document,
            Path = new FilePath(SeedsPath),
        };
        RecordingPage page = new RecordingPage();
        LinkPreviewer previewer = Create(page, new EchoRenderer { Found = [seeds] });
        await previewer.AnswerAsync(Request("Seed%20list.md", 7));
        await previewer.AnswerAsync(Request("Seed%20list.md#beans", 8));

        // Act (When)
        await previewer.AnswerAsync(Request("Seeds", 9, 7));

        // Assert (Then)
        Assert.AreEqual("Seed list", page.Previews[2].Preview?.Title, "The link should be found in its preview.");
    }

    /// <summary>
    /// Unit test to verify that a link clicked in a preview the host never answered with a note is found among none,
    /// so it is never followed from the wrong note.
    /// </summary>
    /// <param name="number">The request the clicked preview answered.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow(6)]
    [DataRow(8)]
    public async Task LinksFor_OtherPreview_GivesNone(int number)
    {
        // Arrange (Given)
        DocumentLink beds = new DocumentLink { Address = new LinkAddress("Beds.md"), Kind = LinkKind.Document };
        LinkPreviewer previewer = Create(new RecordingPage(), new EchoRenderer { Found = [beds] });
        await previewer.AnswerAsync(Request("Seed%20list.md", 7));
        await previewer.AnswerAsync(Request("Frost.md", 8));

        // Act (When)
        DocumentLink[] links = previewer.LinksFor(Click("Beds.md", number));

        // Assert (Then)
        Assert.IsEmpty(links, "Only the newest preview shown should have links to follow.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes the previewer, with the shown tab's links and a reader that knows only the seed list.
    /// </summary>
    /// <param name="page">The page.</param>
    /// <param name="renderer">The renderer.</param>
    /// <returns>The previewer.</returns>
    private static LinkPreviewer Create(RecordingPage page, EchoRenderer renderer)
    {
        DocumentRenderer documents = new DocumentRenderer(renderer, new DefaultSettings());
        TabStripViewModel tabs = new TabStripViewModel();
        TabSnapshot planting = new TabSnapshot
        {
            Id = ShownTab,
            Path = new DocumentPath(PlantingPath),
            Text = new SessionText("# Planting"),
            Version = new TextVersion(1),
            Mode = TabMode.Read,
            Cursor = new TextPosition(0),
            ScrollTop = new TextPosition(0),
            Modified = true,
            ReadOnly = false,
            Disk = DiskState.Current,
        };
        tabs.Select(planting);
        return new LinkPreviewer(page, () => Links, tabs, new SeedNotes(), documents);
    }

    /// <summary>
    /// Makes a request for a link's preview.
    /// </summary>
    /// <param name="address">The link's address.</param>
    /// <param name="number">The request's number.</param>
    /// <param name="preview">The request the preview the link is in answered, or <see langword="null"/>.</param>
    /// <returns>The request.</returns>
    private static LinkPreviewRequested Request(string address, int number, int? preview = null)
    {
        return new LinkPreviewRequested
        {
            Tab = ShownTab,
            Address = new LinkAddress(address),
            Request = new PreviewRequest(number),
            Preview = preview is { } within ? new PreviewRequest(within) : null,
        };
    }

    /// <summary>
    /// Makes a click on a link, in the document or in a preview.
    /// </summary>
    /// <param name="address">The link's address.</param>
    /// <param name="preview">The request the preview answered, or <see langword="null"/> for the document.</param>
    /// <returns>The click.</returns>
    private static LinkActivated Click(string address, int? preview)
    {
        return new LinkActivated
        {
            Tab = ShownTab,
            Address = new LinkAddress(address),
            Preview = preview is { } number ? new PreviewRequest(number) : null,
        };
    }

    #endregion Private Methods

    /// <summary>
    /// Reads only the invented seed list.
    /// </summary>
    private sealed class SeedNotes : INoteReader
    {
        /// <inheritdoc/>
        public Task<SessionText?> ReadAsync(DocumentPath path, CancellationToken cancellationToken = default)
        {
            SessionText? text = path.Value == SeedsPath ? new SessionText("# Seeds") : null;
            return Task.FromResult(text);
        }
    }

    /// <summary>
    /// Renders text as one paragraph holding it, and records where each document was rendered from.
    /// </summary>
    private sealed class EchoRenderer : IMarkdownRenderer
    {
        /// <summary>
        /// Gets the locations rendered from, in order.
        /// </summary>
        public List<DocumentLocation?> Locations { get; } = [];

        /// <summary>
        /// Gets the links every render finds.
        /// </summary>
        public DocumentLink[] Found { get; init; } = [];

        /// <inheritdoc/>
        public RenderedDocument Render(MarkdownSource source, DocumentLocation? location, RenderOptions options)
        {
            this.Locations.Add(location);
            return new RenderedDocument
            {
                Outcome = RenderOutcome.Rendered,
                Body = new HtmlFragment("<p>" + source.Value + "</p>"),
                Outline = [],
                Properties = [],
                Links = this.Found,
                Images = [],
            };
        }
    }

    /// <summary>
    /// The default settings, which never change.
    /// </summary>
    private sealed class DefaultSettings : ISettingsStore
    {
        /// <inheritdoc/>
        public event EventHandler? Changed
        {
            add
            {
                // These settings never change.
            }

            remove
            {
                // These settings never change.
            }
        }

        /// <inheritdoc/>
        public AppSettings Current { get; } = AppSettings.Default;

        /// <inheritdoc/>
        public SettingsLoad Load() => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<SettingsSaveStatus> SaveAsync(
            AppSettings settings,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
