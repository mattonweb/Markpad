namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Does what a clicked link calls for, as the renderer resolved it (PRD NAV-3): a Markdown file opens in Markpad; an
/// anchor scrolls to its heading, for the editor, whose page leaves anchors to the host; a link to a heading in another
/// Markdown file opens it, then scrolls to the heading once its headings are in; a web address or another file opens
/// outside Markpad once the user confirms it; a link to nothing says so.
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
    /// Scrolls to the heading an anchor names, and tells whether one did.
    /// </summary>
    private readonly Func<string, bool> _revealAnchor;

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
    /// <param name="revealAnchor">Scrolls to the heading an anchor names, and tells whether one did.</param>
    public LinkFollower(IWindowServices window, Func<FilePath, Task> openDocument, Func<string, bool> revealAnchor)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(openDocument);
        ArgumentNullException.ThrowIfNull(revealAnchor);
        this._window = window;
        this._openDocument = openDocument;
        this._revealAnchor = revealAnchor;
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
        this._awaited = link is { Kind: LinkKind.Document, Anchor: not null } ? link : null;
        switch (link?.Kind)
        {
            case LinkKind.Anchor:
                string anchor = Uri.UnescapeDataString(address.Value.TrimStart('#'));
                return this._revealAnchor(anchor) ? string.Empty : $"No heading here has the anchor {address.Value}.";
            case LinkKind.Document when link.Path is { } path:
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
    /// Scrolls to the heading the last followed link named in another file, once that file is shown with its
    /// headings. In Live Preview they come with the tab's first map, after the tab is shown with none. A file with
    /// headings but not that one stays where it opened, at the top.
    /// </summary>
    /// <param name="shown">The shown tab's file, or <see langword="null"/> for one not yet saved.</param>
    /// <param name="headings">The shown tab's headings.</param>
    public void RevealAwaited(DocumentPath? shown, OutlineHeading[] headings)
    {
        ArgumentNullException.ThrowIfNull(headings);
        if (this._awaited is not { Path: { } path, Anchor: { } anchor } || headings.Length == 0
            || !string.Equals(shown?.Value, path.Value, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        this._awaited = null;
        this._revealAnchor(anchor.Value);
    }

    #endregion Public Methods

    #region Private Methods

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
