namespace Markpad.Adapter.Markdown.Parsers;

using Markdig.Parsers;
using Markdig.Syntax;

/// <summary>
/// TOML front matter: the lines between <c>+++</c> at the very top of a document, as Hugo writes it. It is never
/// rendered in place; <see cref="Services.PropertiesSectionWriter"/> draws it as the properties table, as it does YAML
/// front matter between <c>---</c> lines (PRD GFM-8).
/// </summary>
internal sealed class TomlFrontMatterBlock : CodeBlock
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TomlFrontMatterBlock"/> class.
    /// </summary>
    /// <param name="parser">The parser that opened it.</param>
    public TomlFrontMatterBlock(BlockParser parser)
        : base(parser)
    {
    }
}
