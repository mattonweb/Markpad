namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Reads the Obsidian vault a document is in, so pasted and dropped images go where the vault says (PRD IMG-9).
/// </summary>
public interface IVaultReader
{
    /// <summary>
    /// Finds the folder the vault puts new attachments in: its <c>attachmentFolderPath</c> setting in
    /// <c>.obsidian/app.json</c>, or the vault's own folder when the setting is missing or cannot be read, as in
    /// Obsidian. A setting that would lead out of the vault also gives the vault's own folder.
    /// </summary>
    /// <param name="document">The document an image is being added to.</param>
    /// <returns>The folder, or <see langword="null"/> when the document is in no vault.</returns>
    FolderLocation? AttachmentFolderOf(DocumentLocation document);
}
