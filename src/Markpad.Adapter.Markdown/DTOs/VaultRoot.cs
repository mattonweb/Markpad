namespace Markpad.Adapter.Markdown.DTOs;

using System;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The folder a document's wikilinks are looked up under: its Obsidian vault, or its own folder when it is in none.
/// </summary>
internal sealed record VaultRoot
{
    /// <summary>
    /// Gets the folder's full path.
    /// </summary>
    required public FolderLocation Folder { get; init; }

    /// <summary>
    /// Gets a value indicating whether the folder holds a <c>.obsidian</c> folder, which makes it a vault.
    /// </summary>
    required public bool IsVault { get; init; }

    /// <summary>
    /// Gets when the folder was found, so a remembered answer is checked again after a while.
    /// </summary>
    required public DateTimeOffset FoundAt { get; init; }
}
