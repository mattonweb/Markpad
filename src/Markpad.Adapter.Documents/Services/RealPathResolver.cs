namespace Markpad.Adapter.Documents.Services;

using System;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// Resolves a path to the real file behind every junction and symbolic link on it, at any level (docs/SDD.md section
/// 5.1, PRD OPEN-13). Saving and watching the real file leaves the links in place.
/// </summary>
internal sealed class RealPathResolver
{
    /// <summary>
    /// How many times a path is resolved again after a link led somewhere with links of its own, before giving up on
    /// a loop.
    /// </summary>
    private const int MaximumPasses = 16;

    #region Private Fields

    /// <summary>
    /// The file system the path is on.
    /// </summary>
    private readonly IFileSystem _fileSystem;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="RealPathResolver"/> class.
    /// </summary>
    /// <param name="fileSystem">The file system the path is on.</param>
    public RealPathResolver(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        this._fileSystem = fileSystem;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Resolves a path. A part of the path that does not exist yet, such as the file of a Save As, is kept as it is.
    /// </summary>
    /// <param name="path">The path as the user gave it.</param>
    /// <returns>The real path.</returns>
    /// <exception cref="IOException">The links form a loop, or a link could not be read.</exception>
    public DocumentPath Resolve(DocumentPath path)
    {
        string current = this._fileSystem.Path.GetFullPath(path.Value);
        string next = this.ResolveOnce(current);
        int passes = 1;
        while (!string.Equals(next, current, StringComparison.Ordinal) && passes < MaximumPasses)
        {
            current = next;
            next = this.ResolveOnce(current);
            passes++;
        }

        return string.Equals(next, current, StringComparison.Ordinal)
            ? new DocumentPath(next)
            : throw new IOException($"The links on '{path.Value}' form a loop.");
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Walks a full path from its root, replacing each part that is a link with the link's final target.
    /// </summary>
    /// <param name="full">The full path.</param>
    /// <returns>The path with every link on it followed once.</returns>
    private string ResolveOnce(string full)
    {
        string root = this._fileSystem.Path.GetPathRoot(full) ?? string.Empty;
        IPath paths = this._fileSystem.Path;
        char[] separators = [paths.DirectorySeparatorChar, paths.AltDirectorySeparatorChar];
        return full
            .Substring(root.Length)
            .Split(separators, StringSplitOptions.RemoveEmptyEntries)
            .Aggregate(root, (resolved, part) => this.Follow(this._fileSystem.Path.Combine(resolved, part)));
    }

    /// <summary>
    /// Follows one path to its final target when it is a junction or symbolic link.
    /// </summary>
    /// <param name="path">A full path whose parent is already resolved.</param>
    /// <returns>The target's full path, or the path itself when it is not a link.</returns>
    private string Follow(string path)
    {
        IFileSystemInfo info = this._fileSystem.Directory.Exists(path)
            ? this._fileSystem.DirectoryInfo.New(path)
            : this._fileSystem.FileInfo.New(path);
        IFileSystemInfo? target = info.LinkTarget is null ? null : info.ResolveLinkTarget(returnFinalTarget: true);
        return target?.FullName ?? path;
    }

    #endregion
}
