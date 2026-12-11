namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Does what a clicked link calls for, as the renderer resolved it (PRD NAV-3): a Markdown file opens in Markpad; an
/// anchor scrolls to its heading or its <c>^id</c> block, for the editor, whose page leaves anchors to the host; a link
/// to a heading or block in another Markdown file opens it, then scrolls once its headings and blocks are in, and one
/// in the shown file, named by its file name, scrolls at once; a web address or another file opens outside Markpad
/// once the user confirms it; a link to nothing says so.
/// </summary>
internal sealed class LinkFollower
{
    /// <summary>
    /// Confirms and hands targets to Windows.
    /// </summary>
    private readonly IWindowServices _window;

    /// <summary>
    /// Opens a Markdown file in Markpad.
    /// </summary>
    private readonly Func<FilePath, Task> _openDocument;

    /// <summary>
    /// Scrolls the shown tab to a place in its text.
    /// </summary>
    private readonly Action<SourceOffset> _reveal;

    /// <summary>
    /// What a link can scroll to in the shown tab.
    /// </summary>
    private LinkTargets _shown = LinkTargets.None;

    /// <summary>
    /// The last followed link, when it opened another Markdown file at a heading that has not been scrolled to yet.
    /// </summary>
    private DocumentLink? _awaited;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LinkFollower"/> class.
    /// </summary>
    /// <param name="window">Confirms and hands targets to Windows.</param>
    /// <param name="openDocument">Opens a Markdown file in Markpad.</param>
    /// <param name="reveal">Scrolls the shown tab to a place in its text.</param>
    public LinkFollower(IWindowServices window, Func<FilePath, Task> openDocument, Action<SourceOffset> reveal)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(openDocument);
        ArgumentNullException.ThrowIfNull(reveal);
        this._window = window;
        this._openDocument = openDocument;
        this._reveal = reveal;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Follows a link the page reported.
    /// </summary>
    /// <param name="links">The shown document's links, as the renderer resolved them.</param>
    /// <param name="address">The link's address, as the page reported it.</param>
    /// <returns>The notice to show, or an empty string.</returns>
    public async Task<string> FollowAsync(DocumentLink[] links, LinkAddress address)
    {
        ArgumentNullException.ThrowIfNull(links);
        DocumentLink? link = links.FirstOrDefault(candidate => candidate.Address == address);
        this._awaited = null;
        switch (link?.Kind)
        {
            case LinkKind.Anchor:
                return this.RevealOrSay(Uri.UnescapeDataString(address.Value.TrimStart('#')));
            case LinkKind.Document when link is { Path: { } path, Anchor: { } target } && this.IsShown(path):
                return this.RevealOrSay(target.Value);
            case LinkKind.Document when link.Path is { } path:
                this._awaited = link.Anchor is null ? null : link;
                await this._openDocument(path).ConfigureAwait(true);
                return string.Empty;
            case LinkKind.Web when link.WebAddress is { } webAddress:
                return await this
                    .LaunchAsync(webAddress.AbsoluteUri, () => this._window.LaunchAsync(webAddress))
                    .ConfigureAwait(true);
            case LinkKind.File when link.Path is { } path:
                return await this.LaunchAsync(path.Value, () => this._window.LaunchAsync(path)).ConfigureAwait(true);
            case LinkKind.Unresolved:
                return $"The link's target was not found: {address.Value}";
            default:
                return $"Markpad cannot follow the link '{address.Value}'.";
        }
    }

    /// <summary>
    /// Takes what a link can scroll to in the shown tab, each time its headings or blocks change, and scrolls to the
    /// heading or block the last followed link named in another file once that file is shown with them. In Live
    /// Preview they come with the tab's first map, after the tab is shown with none. A file with headings or blocks
    /// but not the one named stays where it opened, at the top.
    /// </summary>
    /// <param name="path">The shown tab's file, or <see langword="null"/> for one not yet saved.</param>
    /// <param name="headings">The shown tab's headings.</param>
    /// <param name="blocks">The shown tab's blocks that an identifier names.</param>
    public void Show(DocumentPath? path, OutlineHeading[] headings, AnchoredBlock[] blocks)
    {
        ArgumentNullException.ThrowIfNull(headings);
        ArgumentNullException.ThrowIfNull(blocks);
        this._shown = new LinkTargets { Path = path, Headings = headings, Blocks = blocks };
        if (this._awaited is not { Path: { } linked, Anchor: { } anchor } || !this.IsShown(linked)
            || headings.Length + blocks.Length == 0)
        {
            return;
        }

        this._awaited = null;
        this.Reveal(anchor.Value);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Tells whether a file is the shown tab's.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns><see langword="true"/> when the shown tab is that file.</returns>
    private bool IsShown(FilePath path)
    {
        return string.Equals(this._shown.Path?.Value, path.Value, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Scrolls the shown tab to the heading or block an anchor names.
    /// </summary>
    /// <param name="anchor">The anchor, without its <c>#</c>, percent-decoded: a heading's, or <c>^id</c>.</param>
    /// <returns>Whether a heading or block has it.</returns>
    private bool Reveal(string anchor)
    {
        SourceOffset? position = anchor.Length == 0
            ? null
            : this._shown.Headings.FirstOrDefault(heading => heading.Anchor.Value == anchor)?.Position
                ?? this._shown.Blocks.FirstOrDefault(block => block.Anchor.Value == anchor)?.Position;
        if (position is not { } place)
        {
            return false;
        }

        this._reveal(place);
        return true;
    }

    /// <summary>
    /// Scrolls the shown tab to the heading or block an anchor names, or says none has it.
    /// </summary>
    /// <param name="anchor">The anchor, without its <c>#</c>, percent-decoded.</param>
    /// <returns>The notice to show, or an empty string.</returns>
    private string RevealOrSay(string anchor)
    {
        return this.Reveal(anchor) ? string.Empty : $"No heading or block here has the anchor #{anchor}.";
    }

    /// <summary>
    /// Opens a target outside Markpad once the user confirms it.
    /// </summary>
    /// <param name="target">The target, as the user sees it.</param>
    /// <param name="launch">Hands the target to Windows.</param>
    /// <returns>The notice when Windows refused it, or an empty string.</returns>
    private async Task<string> LaunchAsync(string target, Func<Task<bool>> launch)
    {
        if (!await this._window.ConfirmOpenAsync(target).ConfigureAwait(true))
        {
            return string.Empty;
        }

        return await launch().ConfigureAwait(true) ? string.Empty : $"The system could not open {target}.";
    }

    #endregion Private Methods
}
