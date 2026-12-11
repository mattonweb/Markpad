namespace Markpad.Adapter.Markdown.Services;

using System.Linq;
using Markdig.Extensions.Yaml;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.Parsers;

/// <summary>
/// Finds a document's front matter, YAML between <c>---</c> lines or TOML between <c>+++</c> lines, which the
/// properties table draws and nothing else renders (PRD GFM-8).
/// </summary>
internal static class FrontMatterBlocks
{
    #region Public Methods

    /// <summary>
    /// Tells whether a block is front matter, in either format.
    /// </summary>
    /// <param name="block">The block.</param>
    /// <returns><see langword="true"/> for front matter.</returns>
    public static bool Is(Block block)
    {
        return block is YamlFrontMatterBlock or TomlFrontMatterBlock;
    }

    /// <summary>
    /// Finds a document's front matter.
    /// </summary>
    /// <param name="document">The document, parsed.</param>
    /// <returns>The front matter, or <see langword="null"/> when the document has none.</returns>
    public static CodeBlock? Find(MarkdownDocument document)
    {
        return document.FirstOrDefault(Is) as CodeBlock;
    }

    #endregion
}
