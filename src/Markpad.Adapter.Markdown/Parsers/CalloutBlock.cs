namespace Markpad.Adapter.Markdown.Parsers;

using Markdig.Parsers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// A quote that starts with a callout marker, written <c>&gt; [!kind]- Title</c> (PRD OBS-4). Its first line's
/// marker and title are taken out of the quote's first paragraph; the rest of the quote is its body.
/// </summary>
internal sealed class CalloutBlock : QuoteBlock
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CalloutBlock"/> class.
    /// </summary>
    /// <param name="parser">The parser of the quote it replaces.</param>
    public CalloutBlock(BlockParser? parser)
        : base(parser)
    {
    }

    /// <summary>
    /// Gets the kind.
    /// </summary>
    required public CalloutKind Kind { get; init; }

    /// <summary>
    /// Gets the kind as written, which the default title shows.
    /// </summary>
    required public string Written { get; init; }

    /// <summary>
    /// Gets whether it folds, and how it starts.
    /// </summary>
    required public CalloutFold Fold { get; init; }

    /// <summary>
    /// Gets the source of the <c>[!kind]</c> marker, with its <c>-</c> or <c>+</c>.
    /// </summary>
    required public SourceSpan MarkerSpan { get; init; }

    /// <summary>
    /// Gets the title written after the marker, or <see langword="null"/> when the default title shows.
    /// </summary>
    public ContainerInline? Title { get; init; }
}
