namespace Markpad.Orchestrator.Workspace.Contracts;

using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Saves pasted and dropped images into a tab's attachment folder (PRD IMG-9, docs/SDD.md section 4.5): the vault's
/// own in an Obsidian vault, and otherwise the folder the <c>attachmentFolder</c> setting names beside the document.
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
}
