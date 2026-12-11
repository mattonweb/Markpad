namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Services;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Answers the page when the pointer rests on a link (docs/SDD.md section 12.23): a link to a Markdown note, as the
/// shown tab's render or map resolved it, gets the note rendered, from its tab when one holds it; every other link
/// gets no preview. A link clicked in the preview is followed as the linked note resolves it.
/// </summary>
internal sealed class LinkPreviewer
{
    /// <summary>
    /// The document page, which asks and shows the answer.
    /// </summary>
    private readonly IDocumentPage _page;

    /// <summary>
    /// Gives the shown tab's links, from its newest render or map.
    /// </summary>
    private readonly Func<DocumentLink[]> _links;

    /// <summary>
    /// Reads the linked note.
    /// </summary>
    private readonly INoteReader _notes;

    /// <summary>
    /// Renders the linked note.
    /// </summary>
    private readonly DocumentRenderer _renderer;

    /// <summary>
    /// The request the newest answer with a preview answered, which a link clicked in the popup names.
    /// </summary>
    private PreviewRequest? _shown;

    /// <summary>
    /// The newest preview's links, resolved from the linked note's folder, its anchors leading into that note.
    /// </summary>
    private DocumentLink[] _shownLinks = [];

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LinkPreviewer"/> class, which answers the page's requests from
    /// now on.
    /// </summary>
    /// <param name="page">The document page.</param>
    /// <param name="links">Gives the shown tab's links.</param>
    /// <param name="notes">Reads the linked note.</param>
    /// <param name="renderer">Renders the linked note.</param>
    public LinkPreviewer(IDocumentPage page, Func<DocumentLink[]> links, INoteReader notes, DocumentRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(notes);
        ArgumentNullException.ThrowIfNull(renderer);
        this._page = page;
        this._links = links;
        this._notes = notes;
        this._renderer = renderer;
        page.MessageReceived += this.OnPageMessage;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Answers a request for a link's preview, with none when the link does not lead to a Markdown note that can be
    /// read.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>A task that completes when the page has the answer.</returns>
    public async Task AnswerAsync(LinkPreviewRequested request)
    {
        ArgumentNullException.ThrowIfNull(request);
        (LinkPreview? preview, DocumentLink[] links) = await this.PreviewAsync(request.Address).ConfigureAwait(true);
        if (preview is not null)
        {
            this._shown = request.Request;
            this._shownLinks = links;
        }

        await this._page.ShowLinkPreviewAsync(request.Request, preview).ConfigureAwait(true);
    }

    /// <summary>
    /// Gives the links a clicked link is found among: the shown tab's for a link in the document, and the newest
    /// preview's for a link in a preview, since its addresses lead from the linked note. A link in an older preview
    /// is found among none.
    /// </summary>
    /// <param name="link">The click the page reported.</param>
    /// <returns>The links.</returns>
    public DocumentLink[] LinksFor(LinkActivated link)
    {
        ArgumentNullException.ThrowIfNull(link);
        if (link.Preview is not { } preview)
        {
            return this._links();
        }

        return preview == this._shown ? this._shownLinks : [];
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
        if (link.Kind != LinkKind.Anchor)
        {
            return link;
        }

        string target = Uri.UnescapeDataString(link.Address.Value.TrimStart('#'));
        HeadingAnchor? anchor = target.Length == 0 ? null : new HeadingAnchor(target);
        return link with { Kind = LinkKind.Document, Path = note, Anchor = anchor };
    }

    /// <summary>
    /// Makes a link's preview.
    /// </summary>
    /// <param name="address">The link's address.</param>
    /// <returns>The preview, or <see langword="null"/> for none, and the note's links.</returns>
    private async Task<(LinkPreview? Preview, DocumentLink[] Links)> PreviewAsync(LinkAddress address)
    {
        DocumentLink? link = this._links().FirstOrDefault(candidate => candidate.Address == address);
        if (link is not { Kind: LinkKind.Document, Path: { } path })
        {
            return (null, []);
        }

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
            Anchor = link.Anchor,
            Body = rendered.Body,
        };
        return (preview, [.. rendered.Links.Select(noted => IntoNote(noted, path))]);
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
