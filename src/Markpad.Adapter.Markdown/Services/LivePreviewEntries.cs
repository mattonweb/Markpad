namespace Markpad.Adapter.Markdown.Services;

using System.Collections.Generic;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Makes Live Preview entries from offsets, leaving out any that would cover no text.
/// </summary>
internal static class LivePreviewEntries
{
    #region Public Methods

    /// <summary>
    /// Makes a range.
    /// </summary>
    /// <param name="from">Where it starts.</param>
    /// <param name="to">Where it ends, not included.</param>
    /// <returns>The range.</returns>
    public static SourceRange Range(int from, int to)
    {
        return new SourceRange(new SourceOffset(from), new SourceOffset(to));
    }

    /// <summary>
    /// Makes a style entry.
    /// </summary>
    /// <param name="from">Where the styled text starts.</param>
    /// <param name="to">Where it ends, not included.</param>
    /// <param name="kind">The style.</param>
    /// <param name="address">A link's address, for a link or a wikilink only.</param>
    /// <returns>The entry, or nothing when the range is empty.</returns>
    public static IEnumerable<LivePreviewEntry> Style(
        int from,
        int to,
        LivePreviewStyleKind kind,
        LinkAddress? address = null)
    {
        return to > from ? [new LivePreviewStyle { Range = Range(from, to), Kind = kind, Address = address }] : [];
    }

    /// <summary>
    /// Makes a callout's style entry, which carries the callout's kind.
    /// </summary>
    /// <param name="from">Where the callout starts.</param>
    /// <param name="to">Where it ends, not included.</param>
    /// <param name="kind">The callout's kind.</param>
    /// <returns>The entry, or nothing when the range is empty.</returns>
    public static IEnumerable<LivePreviewEntry> Callout(int from, int to, CalloutKind kind)
    {
        return to > from
            ? [new LivePreviewStyle { Range = Range(from, to), Kind = LivePreviewStyleKind.Callout, Callout = kind }]
            : [];
    }

    /// <summary>
    /// Makes a hidden-syntax entry.
    /// </summary>
    /// <param name="from">Where the syntax starts.</param>
    /// <param name="to">Where it ends, not included.</param>
    /// <returns>The entry, or nothing when the range is empty.</returns>
    public static IEnumerable<LivePreviewEntry> Hidden(int from, int to)
    {
        return to > from ? [new LivePreviewHidden { Range = Range(from, to) }] : [];
    }

    #endregion
}
