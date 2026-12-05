namespace Markpad.Adapter.Markdown.Services;

using System;
using System.IO;
using System.Linq;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Writes the addresses Markpad puts in a document's HTML for files it found itself: wikilinks, embeds, and the links
/// inside an embedded note.
/// </summary>
internal static class Hrefs
{
    #region Private Fields

    /// <summary>
    /// The characters between a path's parts.
    /// </summary>
    private static readonly char[] Separators = ['/', '\\'];

    #endregion

    #region Public Methods

    /// <summary>
    /// Writes a file's address from a folder, each part percent-encoded and joined with <c>/</c>. A file on another
    /// drive gets a <c>file:</c> address, which only an image can use.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="folder">The folder the address is read from.</param>
    /// <returns>The address.</returns>
    public static string Relative(FilePath file, string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        string relative = Path.GetRelativePath(folder, file.Value);
        return Path.IsPathRooted(relative) ? new Uri(file.Value).AbsoluteUri : Escape(relative);
    }

    /// <summary>
    /// Percent-encodes a path's parts and joins them with <c>/</c>, so the address reads back as the same path.
    /// </summary>
    /// <param name="path">The path, with <c>/</c> or <c>\</c> between its parts.</param>
    /// <returns>The address.</returns>
    public static string Escape(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return string.Join('/', path.Split(Separators).Select(Uri.EscapeDataString));
    }

    /// <summary>
    /// Gives the folder a document is in.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The folder's full path.</returns>
    public static string FolderOf(DocumentLocation document)
    {
        return Path.GetDirectoryName(document.Value) ?? document.Value;
    }

    #endregion
}
