namespace Markpad.Adapter.Markdown.Services;

using System;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using Markdig.Helpers;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Resolves what wikilinks and embeds name (docs/SDD.md section 4.2, PRD OBS-2). A target is looked for beside the
/// note that names it first; a target with a folder in it is then looked for from the vault root; then the vault's
/// file-name index is asked. A target with no extension names a Markdown note, as in Obsidian.
/// </summary>
internal sealed class WikiLinkResolver
{
    #region Private Fields

    /// <summary>
    /// The characters a target may not hold, which would make it a drive, a network path or an address.
    /// </summary>
    private static readonly char[] RefusedCharacters = [':', '*', '?', '"', '<', '>', '|'];

    /// <summary>
    /// Finds the vault root a note's links are looked up under.
    /// </summary>
    private readonly VaultRoots _roots;

    /// <summary>
    /// Finds files by name under a vault root.
    /// </summary>
    private readonly VaultIndex _index;

    /// <summary>
    /// Tells whether a file is there.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WikiLinkResolver"/> class.
    /// </summary>
    /// <param name="roots">Finds the vault root a note's links are looked up under.</param>
    /// <param name="index">Finds files by name under a vault root.</param>
    /// <param name="fileSystem">Tells whether a file is there.</param>
    public WikiLinkResolver(VaultRoots roots, VaultIndex index, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(index);
        ArgumentNullException.ThrowIfNull(fileSystem);
        this._roots = roots;
        this._index = index;
        this._fileSystem = fileSystem;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Resolves a wikilink's or an embed's target. A heading or block in the same note, written
    /// <c>[[#Heading]]</c>, resolves to the note itself.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="scope">Where the render's links resolve from.</param>
    /// <returns>The address for the HTML, and the file found.</returns>
    public WikiResolution Resolve(WikiTarget target, LinkScope scope)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(scope);
        string fragment = FragmentOf(target.Fragment);
        if (target.Path.Length == 0)
        {
            FilePath? here = fragment.Length > 0 && scope.Location is { } note ? new FilePath(note.Value) : null;
            return new WikiResolution { Href = fragment.Length > 0 ? fragment : "#", Path = here };
        }

        FilePath? file = scope.Location is { } location ? this.Find(target.Path, location) : null;
        DocumentLocation? page = scope.Page ?? scope.Location;
        string href = file is { } found && page is { } shown
            ? Hrefs.Relative(found, Hrefs.FolderOf(shown))
            : Hrefs.Escape(target.Path);
        return new WikiResolution { Href = href + fragment, Path = file };
    }

    /// <summary>
    /// Finds an image an ordinary Markdown link names by its bare file name, the way Obsidian finds it, when the
    /// document is in a vault and no such file is beside it (PRD IMG-2).
    /// </summary>
    /// <param name="fileName">The file name, with no folder.</param>
    /// <param name="location">The document.</param>
    /// <returns>The file, or <see langword="null"/> when the document is in no vault or the vault has none.</returns>
    public FilePath? FindInVault(string fileName, DocumentLocation location)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        if (!IsPlainRelative(fileName) || fileName.IndexOfAny(['/', '\\']) >= 0)
        {
            return null;
        }

        VaultRoot root = this._roots.Of(Hrefs.FolderOf(location));
        return root.IsVault ? this._index.Find(root, fileName, null) : null;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Writes the part of an address after <c>#</c>: a block's identifier as written, or a heading's anchor as
    /// GitHub makes it. Of nested headings, written <c>Note#Part#Section</c>, the last is used.
    /// </summary>
    /// <param name="fragment">The fragment as written, or <see langword="null"/>.</param>
    /// <returns>The fragment with its <c>#</c>, or an empty string when there is none.</returns>
    private static string FragmentOf(string? fragment)
    {
        string last = fragment?.Split('#').LastOrDefault(static part => part.Trim().Length > 0)?.Trim() ?? string.Empty;
        if (last.Length == 0)
        {
            return string.Empty;
        }

        return "#" + (last.StartsWith('^') ? last : LinkHelper.UrilizeAsGfm(last));
    }

    /// <summary>
    /// Tells whether a target is a plain relative path, which is all a wikilink may name.
    /// </summary>
    /// <param name="path">The target.</param>
    /// <returns><see langword="false"/> for a drive, a network path, a rooted path or a name Windows refuses.</returns>
    private static bool IsPlainRelative(string path)
    {
        return path.IndexOfAny(RefusedCharacters) < 0 && !Path.IsPathRooted(path);
    }

    /// <summary>
    /// Lists the file names to try for a target: a target that is not already a Markdown file's name is tried as a
    /// note first, then as written.
    /// </summary>
    /// <param name="path">The target.</param>
    /// <returns>The names, in order.</returns>
    private static string[] NamesFor(string path)
    {
        bool markdown = path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".markdown", StringComparison.OrdinalIgnoreCase);
        return markdown ? [path] : [path + ".md", path];
    }

    /// <summary>
    /// Finds the file a target names.
    /// </summary>
    /// <param name="path">The target.</param>
    /// <param name="location">The note that names it.</param>
    /// <returns>The file, or <see langword="null"/> when there is none.</returns>
    private FilePath? Find(string path, DocumentLocation location)
    {
        if (!IsPlainRelative(path))
        {
            return null;
        }

        string folder = Hrefs.FolderOf(location);
        VaultRoot root = this._roots.Of(folder);
        return NamesFor(path)
            .Select(name => this.FindName(name, folder, root))
            .FirstOrDefault(static found => found is not null);
    }

    /// <summary>
    /// Finds one file name: beside the note, then from the vault root when it has a folder, then in the index.
    /// </summary>
    /// <param name="name">The name, which may have folders.</param>
    /// <param name="folder">The note's folder.</param>
    /// <param name="root">The vault root.</param>
    /// <returns>The file, or <see langword="null"/> when there is none.</returns>
    private FilePath? FindName(string name, string folder, VaultRoot root)
    {
        if (this.Existing(Path.Combine(folder, name)) is { } beside)
        {
            return beside;
        }

        bool nested = name.IndexOfAny(['/', '\\']) >= 0;
        if (nested && this.Existing(Path.Combine(root.Folder.Value, name)) is { } fromRoot)
        {
            return fromRoot;
        }

        string? ending = nested ? Path.DirectorySeparatorChar + name.Replace('/', Path.DirectorySeparatorChar) : null;
        return this._index.Find(root, Path.GetFileName(name), ending);
    }

    /// <summary>
    /// Gives a path's full form when a file is there.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The file, or <see langword="null"/> when there is none or Windows cannot name it.</returns>
    private FilePath? Existing(string path)
    {
        try
        {
            string full = Path.GetFullPath(path);
            return this._fileSystem.File.Exists(full) ? new FilePath(full) : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
        catch (PathTooLongException)
        {
            return null;
        }
    }

    #endregion
}
