namespace Markpad.Adapter.Markdown.Parsers;

using Markdig.Syntax.Inlines;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// A callout's <c>[!kind]</c> marker, with its <c>-</c> or <c>+</c>, at the start of a quote. It lives only until the
/// document is parsed, when the quote becomes a <see cref="CalloutBlock"/>.
/// </summary>
internal sealed class CalloutMarkerInline : LeafInline
{
    /// <summary>
    /// Gets the kind the marker names.
    /// </summary>
    required public CalloutKind Kind { get; init; }

    /// <summary>
    /// Gets the kind as written, such as <c>faq</c>, which the default title shows.
    /// </summary>
    required public string Written { get; init; }

    /// <summary>
    /// Gets whether the callout folds, and how it starts.
    /// </summary>
    required public CalloutFold Fold { get; init; }
}
