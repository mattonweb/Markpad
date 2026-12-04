namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Linq;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Reads a document's headings from the syntax tree, for the outline panel.
/// </summary>
internal static class OutlineReader
{
    #region Public Methods

    /// <summary>
    /// Reads every heading, in document order, including headings inside quotes, lists and alerts.
    /// </summary>
    /// <param name="document">The parsed document.</param>
    /// <returns>The headings.</returns>
    public static OutlineHeading[] Read(MarkdownDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return document.Descendants<HeadingBlock>().Select(ToOutlineHeading).ToArray();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Turns one heading block into an outline entry. The anchor is the identifier Markdig's GitHub auto-identifiers
    /// gave the heading while parsing, the same one the rendered HTML carries.
    /// </summary>
    /// <param name="heading">The heading block.</param>
    /// <returns>The outline entry.</returns>
    private static OutlineHeading ToOutlineHeading(HeadingBlock heading)
    {
        HtmlAttributes attributes = heading.GetAttributes();
        int start = heading.Span.Start;
        return new OutlineHeading
        {
            Level = new HeadingLevel(heading.Level),
            Text = new HeadingText(InlineTextReader.Read(heading.Inline)),
            Anchor = new HeadingAnchor(attributes.Id ?? string.Empty),
            Position = new SourceOffset(start),
        };
    }

    #endregion
}
