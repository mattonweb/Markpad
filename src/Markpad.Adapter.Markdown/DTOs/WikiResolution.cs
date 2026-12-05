namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// What a wikilink or an embed resolved to.
/// </summary>
internal sealed record WikiResolution
{
    /// <summary>
    /// Gets the address the HTML carries: the file's path from the shown document's folder, percent-encoded, with
    /// the heading's anchor or the block's identifier after <c>#</c>. For a target that was not found it is the
    /// target as written, encoded the same way.
    /// </summary>
    required public string Href { get; init; }

    /// <summary>
    /// Gets the file found, or <see langword="null"/> when none was.
    /// </summary>
    public FilePath? Path { get; init; }
}
