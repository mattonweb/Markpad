namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Writes the folders the document bar shows before a tab's title, as Obsidian shows a note's folder. A file shows
/// the folder it is in; when another open tab has a file of the same name in a folder of the same name, as two
/// <c>SKILL.md</c> files in two <c>skills</c> folders do, it shows as many folders above as tell the two apart. The tab
/// strip shows the file name alone, since tab space is short; the tab's tooltip shows the full path.
/// </summary>
internal static class Breadcrumbs
{
    /// <summary>
    /// What goes between two folders, and between the last folder and the title.
    /// </summary>
    private const string Separator = " / ";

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
    /// Each tab's folders, outermost first and ending in the separator, as <c>skills / review / </c>; an untitled tab,
    /// or a file at a drive's root, gets an empty string.
    /// </returns>
    public static ImmutableArray<string> Write(IReadOnlyList<DocumentPath?> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ImmutableArray<ImmutableArray<string>> folders = paths.Select(FoldersOf).ToImmutableArray();
        return Enumerable.Range(0, paths.Count)
            .Select(index => Crumbs(paths, folders, index))
            .ToImmutableArray();
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Lists the folders a file is in, nearest first. The drive is not one of them.
    /// </summary>
    /// <param name="path">The file, or <see langword="null"/> for an untitled tab.</param>
    /// <returns>The folders' names.</returns>
    private static ImmutableArray<string> FoldersOf(DocumentPath? path)
    {
        string? folder = path is { } file ? Path.GetDirectoryName(file.Value) : null;
        string root = folder is null ? string.Empty : Path.GetPathRoot(folder) ?? string.Empty;
        string[] names = folder is null
            ? []
            : folder[root.Length..].Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
        return Enumerable.Reverse(names).ToImmutableArray();
    }

    /// <summary>
    /// Writes one tab's folders: the nearest, and one more for each folder it shares, from the nearest out, with
    /// another tab's file of the same name.
    /// </summary>
    /// <param name="paths">Each tab's file.</param>
    /// <param name="folders">Each tab's folders, nearest first.</param>
    /// <param name="index">The tab's place in the strip.</param>
    /// <returns>The tab's folders, outermost first, ending in the separator.</returns>
    private static string Crumbs(
        IReadOnlyList<DocumentPath?> paths,
        ImmutableArray<ImmutableArray<string>> folders,
        int index)
    {
        ImmutableArray<string> own = folders[index];
        string name = NameOf(paths[index]);
        int shared = Enumerable.Range(0, paths.Count)
            .Where(other => other != index && string.Equals(NameOf(paths[other]), name, Comparison))
            .Select(other => SharedCount(own, folders[other]))
            .DefaultIfEmpty(0)
            .Max();
        IEnumerable<string> shown = own.Take(Math.Min(own.Length, shared + 1)).Reverse();
        return string.Concat(shown.Select(static folder => folder + Separator));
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
    /// Counts the folders two files share, from the nearest out, until the first that differs.
    /// </summary>
    /// <param name="first">One file's folders, nearest first.</param>
    /// <param name="second">The other's.</param>
    /// <returns>The count.</returns>
    private static int SharedCount(ImmutableArray<string> first, ImmutableArray<string> second)
    {
        return first.Zip(second)
            .TakeWhile(static pair => string.Equals(pair.First, pair.Second, Comparison))
            .Count();
    }

    #endregion Private Methods
}
