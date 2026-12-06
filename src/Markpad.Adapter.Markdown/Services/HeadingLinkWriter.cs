namespace Markpad.Adapter.Markdown.Services;

using System;
using System.IO;
using System.Linq;
using System.Text;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Writes a link to a heading in the document's own link style (PRD NAV-7): a wikilink in an Obsidian vault, which
/// <see cref="WikiLinkResolver"/> follows to the heading, and a Markdown link to Markdig's anchor elsewhere.
/// </summary>
internal sealed class HeadingLinkWriter : IHeadingLinkWriter
{
    #region Private Fields

    /// <summary>
    /// The characters a wikilink's heading cannot hold, since they end its target, start its alias or name a block.
    /// GitHub's anchors drop them as well, so leaving them out keeps the link to the same anchor.
    /// </summary>
    private static readonly char[] WikiReserved = ['#', '|', '[', ']', '^'];

    /// <summary>
    /// The characters a Markdown link's text escapes, so the text stays plain and inside its brackets.
    /// </summary>
    private static readonly char[] TextReserved = ['\\', '[', ']', '*', '_', '`'];

    /// <summary>
    /// The characters a Markdown link's address encodes, so a file name with them stays one address: a space or a
    /// parenthesis would end it, and <c>#</c> or <c>%</c> would be read as the fragment or an escape.
    /// </summary>
    private static readonly char[] AddressReserved = [' ', '(', ')', '<', '>', '#', '%'];

    /// <summary>
    /// Finds the vault a document is in.
    /// </summary>
    private readonly VaultRoots _roots;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="HeadingLinkWriter"/> class.
    /// </summary>
    /// <param name="roots">Finds the vault a document is in.</param>
    public HeadingLinkWriter(VaultRoots roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        this._roots = roots;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public string? Write(DocumentLocation? document, OutlineHeading heading)
    {
        ArgumentNullException.ThrowIfNull(heading);
        if (document is { } location && this._roots.Of(Hrefs.FolderOf(location)).IsVault)
        {
            return WikiLink(location, heading.Text.Value);
        }

        string anchor = heading.Anchor.Value;
        if (anchor.Length == 0)
        {
            return null;
        }

        string file = document is { } named ? Encode(Path.GetFileName(named.Value)) : string.Empty;
        return "[" + Escape(heading.Text.Value) + "](" + file + "#" + anchor + ")";
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Writes a wikilink to a heading, naming a Markdown note without its <c>.md</c>, as Obsidian does.
    /// </summary>
    /// <param name="document">The note.</param>
    /// <param name="text">The heading's text.</param>
    /// <returns>The wikilink.</returns>
    private static string WikiLink(DocumentLocation document, string text)
    {
        string name = Path.GetFileName(document.Value);
        string note = name.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ? name[..^3] : name;
        string heading = string.Concat(text.Where(static character => !WikiReserved.Contains(character))).Trim();
        return heading.Length == 0 ? "[[" + note + "]]" : "[[" + note + "#" + heading + "]]";
    }

    /// <summary>
    /// Escapes the characters a link's text would otherwise read as Markdown.
    /// </summary>
    /// <param name="text">The heading's plain text.</param>
    /// <returns>The escaped text.</returns>
    private static string Escape(string text)
    {
        StringBuilder escaped = new StringBuilder(text.Length);
        foreach (char character in text)
        {
            escaped.Append(TextReserved.Contains(character) ? "\\" + character : character.ToString());
        }

        return escaped.ToString();
    }

    /// <summary>
    /// Percent-encodes the characters a file name cannot hold in a link's address, leaving the rest as written.
    /// </summary>
    /// <param name="name">The file name.</param>
    /// <returns>The encoded name.</returns>
    private static string Encode(string name)
    {
        StringBuilder encoded = new StringBuilder(name.Length);
        foreach (char character in name)
        {
            encoded.Append(AddressReserved.Contains(character) ? $"%{(int)character:X2}" : character.ToString());
        }

        return encoded.ToString();
    }

    #endregion
}
