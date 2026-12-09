namespace Markpad.Orchestrator.Workspace.Contracts;

using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Saves pasted and dropped images into a tab's attachment folder (PRD IMG-9, docs/SDD.md section 4.5): the vault's
/// own in an Obsidian vault, and otherwise the folder the <c>attachmentFolder</c> setting names beside the document.
/// A dropped file the host knows the path of is linked where it is when it is already the document's or the vault's
/// (PRD IMG-11).
/// </summary>
public interface IAttachments
{
    /// <summary>
    /// Saves an image of at most 50 MB under a name no file in the folder has, and gives the Markdown that links to
    /// it.
    /// </summary>
    /// <param name="tab">The tab the image was pasted or dropped into.</param>
    /// <param name="fileName">
    /// The dropped file's name, or <see langword="null"/> for a pasted image, which the page has encoded as PNG and
    /// which is named from the time.
    /// </param>
    /// <param name="content">The image's bytes.</param>
    /// <param name="cancellationToken">A token that cancels the write.</param>
    /// <returns>How saving went.</returns>
    Task<AttachOutcome> AttachAsync(
        TabId tab,
        string? fileName,
        byte[] content,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gives the Markdown that links a dropped file of any type: where it is, when it is in the document's folder or
    /// below it, or in the document's vault; otherwise from a copy in the attachment folder, under a name no file
    /// there has. An image is linked to show, as <c>![name](path)</c>, and any other file as <c>[name](path)</c>.
    /// </summary>
    /// <param name="tab">The tab the file was dropped into.</param>
    /// <param name="file">The dropped file.</param>
    /// <param name="cancellationToken">A token that cancels the copy.</param>
    /// <returns>How linking went.</returns>
    Task<AttachOutcome> LinkAsync(TabId tab, DocumentPath file, CancellationToken cancellationToken = default);
}
