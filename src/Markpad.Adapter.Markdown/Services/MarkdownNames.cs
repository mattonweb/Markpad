namespace Markpad.Adapter.Markdown.Services;

using System;
using System.IO;
using System.Linq;

/// <summary>
/// Tells a Markdown file by its name, for links, wikilinks and note embeds. The application keeps the same list for
/// the files it opens as Markdown.
/// </summary>
internal static class MarkdownNames
{
    #region Private Fields

    /// <summary>
    /// The extensions of Markdown files.
    /// </summary>
    private static readonly string[] Extensions = [".md", ".markdown", ".mdown", ".mkd"];

    #endregion

    #region Public Methods

    /// <summary>
    /// Gets whether a path or file name has a Markdown extension, in any case.
    /// </summary>
    /// <param name="path">The path or file name.</param>
    /// <returns><see langword="true"/> when it has one.</returns>
    public static bool IsMarkdown(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
    }

    #endregion
}
