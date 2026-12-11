namespace Markpad.Application.Desktop.ViewModels;

using System.IO;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// Tells what kind of document a file or tab holds, and so which modes it may show in: Markdown in Live Preview,
/// Source or Read; a YAML file (<c>.yml</c>, <c>.yaml</c>) or a TOML file (<c>.toml</c>) with its syntax colored; and
/// any file as plain text. A data file never shows as Markdown, and the status bar's switch moves a tab between its
/// file's own kind and plain text (PRD PLAIN-1, PLAIN-2, PLAIN-6).
/// </summary>
internal static class DocumentKinds
{
    #region Public Methods

    /// <summary>
    /// Gets whether a mode shows Markdown, which reads, exports and takes the formatting toolbar.
    /// </summary>
    /// <param name="mode">The mode.</param>
    /// <returns><see langword="true"/> for Live Preview, Source and Read.</returns>
    public static bool IsMarkdown(TabMode mode)
    {
        return mode is TabMode.LivePreview or TabMode.Source or TabMode.Read;
    }

    /// <summary>
    /// Gets the mode Markdown opens in: the one the <c>openMode</c> setting names (PRD OPEN-7).
    /// </summary>
    /// <param name="setting">The setting.</param>
    /// <returns>Read, Source or Live Preview.</returns>
    public static TabMode MarkdownModeOf(OpenMode setting)
    {
        return setting switch
        {
            OpenMode.Read => TabMode.Read,
            OpenMode.Source => TabMode.Source,
            _ => TabMode.LivePreview,
        };
    }

    /// <summary>
    /// Gets the mode a data file shows its syntax in, by its extension in any case.
    /// </summary>
    /// <param name="path">The path or file name.</param>
    /// <returns>
    /// <see cref="TabMode.Yaml"/>, <see cref="TabMode.Toml"/>, or <see langword="null"/> for any other file.
    /// </returns>
    public static TabMode? DataModeOf(string path)
    {
        return Path.GetExtension(path).ToUpperInvariant() switch
        {
            ".YML" or ".YAML" => TabMode.Yaml,
            ".TOML" => TabMode.Toml,
            _ => null,
        };
    }

    /// <summary>
    /// Gets the mode a file opens in: Markdown in the mode the settings name, a data file in its own, and any other
    /// file as plain text.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="markdownMode">The mode Markdown opens in.</param>
    /// <returns>The mode.</returns>
    public static TabMode OpenModeOf(string path, TabMode markdownMode)
    {
        return MarkdownFiles.HasMarkdownExtension(path) ? markdownMode : DataModeOf(path) ?? TabMode.PlainText;
    }

    /// <summary>
    /// Gets the mode the status bar's switch moves a tab to: plain text from any other mode, and from plain text the
    /// file's own kind, which is Markdown for any file that is not a data file and for an untitled tab.
    /// </summary>
    /// <param name="mode">The tab's mode.</param>
    /// <param name="path">The tab's file, or <see langword="null"/> while it is untitled.</param>
    /// <param name="markdownMode">The mode Markdown opens in.</param>
    /// <returns>The mode.</returns>
    public static TabMode SwitchedFrom(TabMode mode, string? path, TabMode markdownMode)
    {
        if (mode != TabMode.PlainText)
        {
            return TabMode.PlainText;
        }

        return (path is null ? null : DataModeOf(path)) ?? markdownMode;
    }

    /// <summary>
    /// Gets the mode a tab shows in once Save As has given it a new file: the mode it had while the file's kind is the
    /// same, so a switch the user made holds, and otherwise the mode the new file opens in, as if opened afresh. A
    /// Markdown tab saved as Markdown keeps its Markdown mode, Read, Source or Live Preview.
    /// </summary>
    /// <param name="mode">The tab's mode.</param>
    /// <param name="oldPath">The tab's file before, or <see langword="null"/> while it was untitled.</param>
    /// <param name="newPath">The file Save As wrote.</param>
    /// <param name="markdownMode">The mode Markdown opens in.</param>
    /// <returns>The mode.</returns>
    public static TabMode SavedAsModeOf(TabMode mode, string? oldPath, string newPath, TabMode markdownMode)
    {
        TabMode opened = OpenModeOf(newPath, markdownMode);
        bool sameKind = oldPath is not null && OpenModeOf(oldPath, markdownMode) == opened;
        return sameKind || (IsMarkdown(mode) && IsMarkdown(opened)) ? mode : opened;
    }

    /// <summary>
    /// Gets how the status bar names a mode's kind.
    /// </summary>
    /// <param name="mode">The mode.</param>
    /// <returns><c>Markdown</c>, <c>YAML</c>, <c>TOML</c> or <c>Plain text</c>.</returns>
    public static string NameOf(TabMode mode)
    {
        return mode switch
        {
            TabMode.PlainText => "Plain text",
            TabMode.Yaml => "YAML",
            TabMode.Toml => "TOML",
            _ => "Markdown",
        };
    }

    #endregion Public Methods
}
