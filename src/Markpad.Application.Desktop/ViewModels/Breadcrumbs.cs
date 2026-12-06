namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Writes the folders the document bar shows before a tab's title, as Obsidian shows a note's folder. A file shows
/// the folder it is in, which lists that folder when clicked; when another open tab has a file of the same name in a
/// folder of the same name, as two <c>SKILL.md</c> files in two <c>skills</c> folders do, it shows the folder above
/// too. Never more than two folders show, to keep the bar short, and the tab strip shows the file name alone, since
/// tab space is short; the tab's tooltip shows the full path.
/// </summary>
internal static class Breadcrumbs
{
    /// <summary>
    /// The most folders a tab's breadcrumbs show.
    /// </summary>
    private const int MostShown = 2;

    /// <summary>
    /// How file and folder names compare: without case, as Windows compares them.
    /// </summary>
    private const StringComparison Comparison = StringComparison.OrdinalIgnoreCase;

    #region Public Methods

    /// <summary>
    /// Writes each tab's folders.
    /// </summary>
    /// <param name="paths">Each tab's file, in tab-strip order, or <see langword="null"/> for an untitled tab.</param>
    /// <returns>
    /// Each tab's folders, outermost first; an untitled tab, or a file at a drive's root, gets none.
    /// </returns>
    public static ImmutableArray<ImmutableArray<FolderCrumb>> Write(IReadOnlyList<DocumentPath?> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ImmutableArray<ImmutableArray<FolderCrumb>> folders = paths
            .Select(static path => path is { } file ? AncestorsOf(Path.GetDirectoryName(file.Value)) : [])
            .ToImmutableArray();
        return Enumerable.Range(0, paths.Count)
            .Select(index => Crumbs(paths, folders, index))
            .ToImmutableArray();
    }

    /// <summary>
    /// Writes a folder's whole path: its drive, then each folder down to it.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The folders, the drive first and the folder itself last.</returns>
    public static ImmutableArray<FolderCrumb> Whole(FolderPath folder)
    {
        string path = Path.TrimEndingDirectorySeparator(folder.Value);
        string root = Path.GetPathRoot(path) ?? path;
        FolderCrumb drive = new FolderCrumb { Name = root.TrimEnd('\\', '/'), Folder = new FolderPath(root) };
        return Enumerable.Reverse(AncestorsOf(path)).Prepend(drive).ToImmutableArray();
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Lists a folder and the folders it is in, nearest first, with only the folder itself a link. The drive is not
    /// one of them.
    /// </summary>
    /// <param name="folder">The folder, or <see langword="null"/> when there is none.</param>
    /// <returns>The folders.</returns>
    private static ImmutableArray<FolderCrumb> AncestorsOf(string? folder)
    {
        ImmutableArray<FolderCrumb>.Builder crumbs = ImmutableArray.CreateBuilder<FolderCrumb>();
        string? current = folder;
        while (current is not null && Path.GetDirectoryName(current) is not null)
        {
            crumbs.Add(new FolderCrumb
            {
                Name = Path.GetFileName(current),
                Folder = new FolderPath(current),
                IsLink = crumbs.Count == 0,
            });
            current = Path.GetDirectoryName(current);
        }

        return crumbs.ToImmutable();
    }

    /// <summary>
    /// Writes one tab's folders: the nearest, and the one above when another tab's file of the same name is in a
    /// folder of the same name.
    /// </summary>
    /// <param name="paths">Each tab's file.</param>
    /// <param name="folders">Each tab's folders, nearest first.</param>
    /// <param name="index">The tab's place in the strip.</param>
    /// <returns>The tab's folders, outermost first.</returns>
    private static ImmutableArray<FolderCrumb> Crumbs(
        IReadOnlyList<DocumentPath?> paths,
        ImmutableArray<ImmutableArray<FolderCrumb>> folders,
        int index)
    {
        ImmutableArray<FolderCrumb> own = folders[index];
        string name = NameOf(paths[index]);
        int shared = Enumerable.Range(0, paths.Count)
            .Where(other => other != index && string.Equals(NameOf(paths[other]), name, Comparison))
            .Select(other => SharedCount(own, folders[other]))
            .DefaultIfEmpty(0)
            .Max();
        int shown = Math.Min(Math.Min(own.Length, shared + 1), MostShown);
        return own.Take(shown).Reverse().ToImmutableArray();
    }

    /// <summary>
    /// Gets a tab's file name.
    /// </summary>
    /// <param name="path">The tab's file, or <see langword="null"/> for an untitled tab.</param>
    /// <returns>The file name, or an empty string for an untitled tab.</returns>
    private static string NameOf(DocumentPath? path)
    {
        return path is { } file ? Path.GetFileName(file.Value) : string.Empty;
    }

    /// <summary>
    /// Counts the folders two files share by name, from the nearest out, until the first that differs.
    /// </summary>
    /// <param name="first">One file's folders, nearest first.</param>
    /// <param name="second">The other's.</param>
    /// <returns>The count.</returns>
    private static int SharedCount(ImmutableArray<FolderCrumb> first, ImmutableArray<FolderCrumb> second)
    {
        return first.Zip(second)
            .TakeWhile(static pair => string.Equals(pair.First.Name, pair.Second.Name, Comparison))
            .Count();
    }

    #endregion Private Methods
}
