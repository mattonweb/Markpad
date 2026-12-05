namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Concurrent;
using System.IO.Abstractions;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Finds the folder a document's wikilinks are looked up under: the nearest folder at or above the document's that
/// holds a <c>.obsidian</c> folder, or the document's own folder when none does (docs/SDD.md section 4.2). Each answer
/// is remembered for a few seconds, since every wikilink in every render asks.
/// </summary>
internal sealed class VaultRoots
{
    #region Private Fields

    /// <summary>
    /// How many folders' answers are remembered before they are all forgotten.
    /// </summary>
    private const int MostRemembered = 256;

    /// <summary>
    /// How long an answer is remembered.
    /// </summary>
    private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The file system the folders are on.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Tells how old a remembered answer is.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// The remembered answers, by the document's folder.
    /// </summary>
    private readonly ConcurrentDictionary<string, VaultRoot> _roots =
        new ConcurrentDictionary<string, VaultRoot>(StringComparer.OrdinalIgnoreCase);

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="VaultRoots"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system the folders are on.</param>
    /// <param name="time">Tells how old a remembered answer is.</param>
    public VaultRoots(IFileSystem fileSystem, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(time);
        this._fileSystem = fileSystem;
        this._time = time;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Finds the root for a document's folder.
    /// </summary>
    /// <param name="folder">The document's folder, as a full path.</param>
    /// <returns>The root.</returns>
    public VaultRoot Of(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        DateTimeOffset now = this._time.GetUtcNow();
        if (this._roots.TryGetValue(folder, out VaultRoot? remembered) && now - remembered.FoundAt < Fresh)
        {
            return remembered;
        }

        if (this._roots.Count >= MostRemembered)
        {
            this._roots.Clear();
        }

        VaultRoot found = this.Find(folder, now);
        this._roots[folder] = found;
        return found;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Looks for a vault at and above a folder.
    /// </summary>
    /// <param name="folder">The document's folder.</param>
    /// <param name="now">The time of the search.</param>
    /// <returns>The nearest vault, or the folder itself.</returns>
    private VaultRoot Find(string folder, DateTimeOffset now)
    {
        IPath paths = this._fileSystem.Path;
        for (string? current = folder; current is not null; current = paths.GetDirectoryName(current))
        {
            if (this._fileSystem.Directory.Exists(paths.Combine(current, ".obsidian")))
            {
                return new VaultRoot { Folder = new FolderLocation(current), IsVault = true, FoundAt = now };
            }
        }

        return new VaultRoot { Folder = new FolderLocation(folder), IsVault = false, FoundAt = now };
    }

    #endregion
}
