namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Services;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Answers the page when the pointer rests on a link (docs/SDD.md sections 12.23 and 12.38): a link to a Markdown
/// note, as the shown tab's render or map resolved it, gets the note rendered, from its tab when one holds it; a link
/// to a heading or block of the shown tab gets the shown tab rendered; every other link gets no preview. A link in a
/// preview is previewed and followed as the note the preview shows resolves it.
/// </summary>
internal sealed class LinkPreviewer
{
    /// <summary>
    /// How many answered previews keep their links: a preview inside a preview names the one it is in, and the page
    /// shows only a few at once.
    /// </summary>
    private const int KeptPreviews = 16;

    /// <summary>
    /// The document page, which asks and shows the answer.
    /// </summary>
    private readonly IDocumentPage _page;

    /// <summary>
    /// Gives the shown tab's links, from its newest render or map.
    /// </summary>
    private readonly Func<DocumentLink[]> _links;

    /// <summary>
    /// The window's tabs, whose selected tab a link to one of its own headings previews.
    /// </summary>
    private readonly TabStripViewModel _tabs;

    /// <summary>
    /// Reads the linked note.
    /// </summary>
    private readonly INoteReader _notes;

    /// <summary>
    /// Renders the linked note.
    /// </summary>
    private readonly DocumentRenderer _renderer;

    /// <summary>
    /// The links of the newest previews answered with a body, by the request each answered, which a link in the popup
    /// names; the oldest is dropped past <see cref="KeptPreviews"/>.
    /// </summary>
    private readonly Dictionary<PreviewRequest, DocumentLink[]> _answered = [];

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LinkPreviewer"/> class, which answers the page's requests from
    /// now on.
    /// </summary>
    /// <param name="page">The document page.</param>
    /// <param name="links">Gives the shown tab's links.</param>
    /// <param name="tabs">The window's tabs.</param>
    /// <param name="notes">Reads the linked note.</param>
    /// <param name="renderer">Renders the linked note.</param>
    public LinkPreviewer(
        IDocumentPage page,
        Func<DocumentLink[]> links,
        TabStripViewModel tabs,
        INoteReader notes,
        DocumentRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(renderer);
        this._page = page;
        this._links = links;
        this._tabs = tabs;
        this._notes = notes;
        this._renderer = renderer;
        page.MessageReceived += this.OnPageMessage;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Answers a request for a link's preview, with none when the link does not lead to a Markdown note that can be
    /// read, or to a place in the shown tab.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>A task that completes when the page has the answer.</returns>
    public async Task AnswerAsync(LinkPreviewRequested request)
    {
        ArgumentNullException.ThrowIfNull(request);
        DocumentLink[] among = this.LinksIn(request.Preview);
        DocumentLink? link = among.FirstOrDefault(candidate => candidate.Address == request.Address);
        (LinkPreview? preview, DocumentLink[] links) = await this.PreviewAsync(request.Tab, link).ConfigureAwait(true);
        if (preview is not null)
        {
            this.Keep(request.Request, links);
        }

        await this._page.ShowLinkPreviewAsync(request.Request, preview).ConfigureAwait(true);
    }

    /// <summary>
    /// Gives the links a clicked link is found among: the shown tab's for a link in the document, and the preview's
    /// for a link in a preview, since its addresses lead from the note the preview shows. A link in a preview no
    /// longer kept is found among none.
    /// </summary>
    /// <param name="link">The click the page reported.</param>
    /// <returns>The links.</returns>
    public DocumentLink[] LinksFor(LinkActivated link)
    {
        ArgumentNullException.ThrowIfNull(link);
        return this.LinksIn(link.Preview);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes a link to a heading or block of the linked note lead into that note, which the shown tab is not: an
    /// anchor alone, such as <c>#beans</c>, names a place in the note that holds it.
    /// </summary>
    /// <param name="link">A link in the linked note.</param>
    /// <param name="note">The linked note.</param>
    /// <returns>The link, leading into the note when it is an anchor.</returns>
    private static DocumentLink IntoNote(DocumentLink link, FilePath note)
    {
        return link.Kind == LinkKind.Anchor
            ? link with { Kind = LinkKind.Document, Path = note, Anchor = AnchorOf(link) }
            : link;
    }

    /// <summary>
    /// Reads the heading or block an anchor alone names, such as <c>beans and peas</c> in <c>#beans%20and%20peas</c>.
    /// </summary>
    /// <param name="link">The anchor.</param>
    /// <returns>The place, or <see langword="null"/> for a bare <c>#</c>.</returns>
    private static HeadingAnchor? AnchorOf(DocumentLink link)
    {
        string target = Uri.UnescapeDataString(link.Address.Value.TrimStart('#'));
        return target.Length == 0 ? null : new HeadingAnchor(target);
    }

    /// <summary>
    /// Gives the links a link the page reports is found among: the shown tab's, or a kept preview's.
    /// </summary>
    /// <param name="preview">The request the preview the link is in answered, or <see langword="null"/>.</param>
    /// <returns>The links, or none for a preview no longer kept.</returns>
    private DocumentLink[] LinksIn(PreviewRequest? preview)
    {
        if (preview is not { } request)
        {
            return this._links();
        }

        return this._answered.GetValueOrDefault(request, []);
    }

    /// <summary>
    /// Keeps a preview's links, for the links in its popup, and drops the oldest kept past
    /// <see cref="KeptPreviews"/>.
    /// </summary>
    /// <param name="request">The request the preview answered.</param>
    /// <param name="links">The links.</param>
    private void Keep(PreviewRequest request, DocumentLink[] links)
    {
        this._answered[request] = links;
        if (this._answered.Count > KeptPreviews)
        {
            this._answered.Remove(this._answered.Keys.MinBy(kept => kept.Value));
        }
    }

    /// <summary>
    /// Makes a link's preview.
    /// </summary>
    /// <param name="tab">The tab the link was found in.</param>
    /// <param name="link">The link, or <see langword="null"/> for an address not listed.</param>
    /// <returns>The preview, or <see langword="null"/> for none, and the links of the note it shows.</returns>
    private async Task<(LinkPreview? Preview, DocumentLink[] Links)> PreviewAsync(TabId tab, DocumentLink? link)
    {
        return link switch
        {
            { Kind: LinkKind.Document, Path: { } path } => await this.NoteAsync(path, link.Anchor).ConfigureAwait(true),
            { Kind: LinkKind.Anchor } => await this.ShownAsync(tab, AnchorOf(link)).ConfigureAwait(true),
            _ => (null, []),
        };
    }

    /// <summary>
    /// Makes the preview of another note, whose anchors lead into it.
    /// </summary>
    /// <param name="path">The note.</param>
    /// <param name="anchor">The heading or block the link names, if any.</param>
    /// <returns>The preview, or <see langword="null"/> when the note cannot be read, and its links.</returns>
    private async Task<(LinkPreview? Preview, DocumentLink[] Links)> NoteAsync(FilePath path, HeadingAnchor? anchor)
    {
        SessionText? text = await this._notes.ReadAsync(new DocumentPath(path.Value)).ConfigureAwait(true);
        if (text is not { } found)
        {
            return (null, []);
        }

        DocumentLocation location = new DocumentLocation(path.Value);
        RenderedDocument rendered = await this._renderer.RenderAsync(location, found).ConfigureAwait(true);
        LinkPreview preview = new LinkPreview
        {
            Title = Path.GetFileNameWithoutExtension(path.Value),
            Anchor = anchor,
            Body = rendered.Body,
        };
        return (preview, [.. rendered.Links.Select(noted => IntoNote(noted, path))]);
    }

    /// <summary>
    /// Makes the preview of a heading or block in the shown tab, from its text as it stands, unsaved changes and all;
    /// its anchors stay in the shown tab.
    /// </summary>
    /// <param name="tab">The tab the link was found in, which must still be shown.</param>
    /// <param name="anchor">The heading or block the link names.</param>
    /// <returns>The preview, or <see langword="null"/> for none, and the tab's links.</returns>
    private async Task<(LinkPreview? Preview, DocumentLink[] Links)> ShownAsync(TabId tab, HeadingAnchor? anchor)
    {
        if (anchor is null || this._tabs.SelectedTab is not { } shown || shown.Id != tab)
        {
            return (null, []);
        }

        if (shown.Snapshot.Text is not { } text)
        {
            return (null, []);
        }

        DocumentLocation? location = shown.Snapshot.Path is { } path ? new DocumentLocation(path.Value) : null;
        RenderedDocument rendered = await this._renderer.RenderAsync(location, text).ConfigureAwait(true);
        LinkPreview preview = new LinkPreview { Title = shown.Title, Anchor = anchor, Body = rendered.Body };
        return (preview, rendered.Links);
    }

    /// <summary>
    /// Answers the page's requests for previews, and leaves every other message to the window.
    /// </summary>
    /// <param name="sender">The page.</param>
    /// <param name="message">The message.</param>
    private void OnPageMessage(object? sender, PageMessage message)
    {
        if (message is LinkPreviewRequested request)
        {
            _ = this.AnswerAsync(request);
        }
    }

    #endregion Private Methods
}
