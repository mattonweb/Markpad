namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Finds files by name under a vault root, through an index of the root built on first use and kept per root
/// (docs/SDD.md section 4.2, PRD OBS-2). Unlike Obsidian, the index takes in folders whose names begin with a period
/// and hidden folders (PRD OPEN-12). It skips only folders that hold no notes, follows junctions and symbolic links,
/// and visits each real folder once, so a link loop cannot hang it. A name the index does not hold builds it again,
/// at most once every few seconds, before the name counts as not found.
/// </summary>
internal sealed class VaultIndex
{
    #region Private Fields

    /// <summary>
    /// How many files one index holds at most.
    /// </summary>
    private const int MostFiles = 20_000;

    /// <summary>
    /// How many roots keep an index before every index is dropped.
    /// </summary>
    private const int MostRoots = 8;

    /// <summary>
    /// How old an index must be before a miss builds it again.
    /// </summary>
    private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The folders the index skips, which hold no notes.
    /// </summary>
    private static readonly FrozenSet<string> SkippedFolders = new[] { ".git", ".obsidian", ".trash", "node_modules" }
        .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The file system the vaults are on.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Tells how old an index is.
    /// </summary>
    private readonly TimeProvider _time;

    /// <summary>
    /// The index of each root, by the root's full path.
    /// </summary>
    private readonly ConcurrentDictionary<string, FileNameIndex> _indexes =
        new ConcurrentDictionary<string, FileNameIndex>(StringComparer.OrdinalIgnoreCase);

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="VaultIndex"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system the vaults are on.</param>
    /// <param name="time">Tells how old an index is.</param>
    public VaultIndex(IFileSystem fileSystem, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(time);
        this._fileSystem = fileSystem;
        this._time = time;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Finds a file by name under a root: the one nearest the root, then the first in alphabetical order.
    /// </summary>
    /// <param name="root">The root.</param>
    /// <param name="fileName">The file's name, compared without case.</param>
    /// <param name="ending">What the file's full path must end with, such as <c>\beds\east.md</c>, or
    /// <see langword="null"/> when any folder will do.</param>
    /// <returns>The file, or <see langword="null"/> when the root holds none.</returns>
    public FilePath? Find(VaultRoot root, string fileName, string? ending)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(fileName);
        string folder = root.Folder.Value;
        FileNameIndex index = this._indexes.TryGetValue(folder, out FileNameIndex? built) ? built : this.Build(folder);
        FilePath? found = Pick(index, fileName, ending);
        if (found is null && this._time.GetUtcNow() - index.BuiltAt >= Fresh)
        {
            found = Pick(this.Build(folder), fileName, ending);
        }

        return found;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Picks a file from an index.
    /// </summary>
    /// <param name="index">The index.</param>
    /// <param name="fileName">The file's name.</param>
    /// <param name="ending">What the file's full path must end with, or <see langword="null"/>.</param>
    /// <returns>The first file that fits, or <see langword="null"/>.</returns>
    private static FilePath? Pick(FileNameIndex index, string fileName, string? ending)
    {
        if (!index.Files.TryGetValue(fileName, out FilePath[]? files))
        {
            return null;
        }

        return files
            .Where(file => ending is null || file.Value.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
            .Select(static file => (FilePath?)file)
            .FirstOrDefault();
    }

    /// <summary>
    /// Gives a folder's real path, through a junction or symbolic link, so each real folder is visited once.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns>Its real full path, without a closing separator.</returns>
    private static string RealPathOf(IDirectoryInfo folder)
    {
        string path = folder.FullName;
        try
        {
            path = folder.LinkTarget is null ? path : folder.ResolveLinkTarget(true)?.FullName ?? path;
        }
        catch (IOException)
        {
            // A broken link is visited by its own path, and lists nothing.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }

        return Path.TrimEndingDirectorySeparator(path);
    }

    /// <summary>
    /// Lists a folder's files and folders, or nothing when Windows refuses.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns>Its entries.</returns>
    private static IFileSystemInfo[] EntriesOf(IDirectoryInfo folder)
    {
        try
        {
            return folder.EnumerateFileSystemInfos().ToArray();
        }
        catch (IOException)
        {
            return [];
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>
    /// Adds a folder's files to the index and queues its folders.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <param name="files">The files found so far, by name.</param>
    /// <param name="folders">The folders still to visit.</param>
    /// <param name="count">How many files were found before this folder.</param>
    /// <returns>How many files have been found now.</returns>
    private static int Visit(
        IDirectoryInfo folder,
        Dictionary<string, List<FilePath>> files,
        Queue<IDirectoryInfo> folders,
        int count)
    {
        int found = count;
        foreach (IFileSystemInfo entry in EntriesOf(folder).TakeWhile(_ => found < MostFiles))
        {
            if (entry is IDirectoryInfo child && !SkippedFolders.Contains(child.Name))
            {
                folders.Enqueue(child);
            }
            else if (entry is IFileInfo file)
            {
                files.TryAdd(file.Name, []);
                files[file.Name].Add(new FilePath(file.FullName));
                found++;
            }
        }

        return found;
    }

    /// <summary>
    /// Builds a root's index, breadth first so the files nearest the root are held when the limit is reached, and
    /// keeps it.
    /// </summary>
    /// <param name="root">The root's full path.</param>
    /// <returns>The index.</returns>
    private FileNameIndex Build(string root)
    {
        Dictionary<string, List<FilePath>> files =
            new Dictionary<string, List<FilePath>>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Queue<IDirectoryInfo> folders = new Queue<IDirectoryInfo>();
        folders.Enqueue(this._fileSystem.DirectoryInfo.New(root));
        int count = 0;
        while (folders.Count > 0 && count < MostFiles)
        {
            IDirectoryInfo folder = folders.Dequeue();
            if (visited.Add(RealPathOf(folder)))
            {
                count = Visit(folder, files, folders, count);
            }
        }

        FileNameIndex index = new FileNameIndex
        {
            Files = files.ToFrozenDictionary(
                static pair => pair.Key,
                static pair => pair.Value
                    .OrderBy(static file => file.Value.Length)
                    .ThenBy(static file => file.Value, StringComparer.OrdinalIgnoreCase)
                    .ToArray(),
                StringComparer.OrdinalIgnoreCase),
            BuiltAt = this._time.GetUtcNow(),
        };
        if (this._indexes.Count >= MostRoots)
        {
            this._indexes.Clear();
        }

        this._indexes[root] = index;
        return index;
    }

    #endregion
}
