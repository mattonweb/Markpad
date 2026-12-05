namespace Markpad.Adapter.Markdown.Parsers;

using System;
using System.Collections.Frozen;
using System.IO;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Parses wikilinks, written <c>[[Note]]</c>, <c>[[Note|label]]</c> or <c>[[Note#Heading]]</c>, and embeds, written
/// the same way after <c>!</c> (PRD OBS-1, OBS-3, OBS-7). A wikilink stays on one line, as in Obsidian. In a table,
/// the label's pipe is written <c>\|</c>, and the backslash is dropped from the target.
/// </summary>
internal sealed class WikiLinkParser : InlineParser
{
    #region Private Fields

    /// <summary>
    /// The extensions of the images an embed shows as a picture, the ones Markpad displays.
    /// </summary>
    private static readonly FrozenSet<string> ImageExtensions =
        new[] { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".svg", ".bmp", ".avif" }
            .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WikiLinkParser"/> class.
    /// </summary>
    public WikiLinkParser()
    {
        this.OpeningCharacters = ['[', '!'];
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public override bool Match(InlineProcessor processor, ref StringSlice slice)
    {
        ArgumentNullException.ThrowIfNull(processor);
        string text = slice.Text;
        int start = slice.Start;
        bool embed = text[start] == '!';
        int open = embed ? start + 1 : start;
        int inner = open + 2;
        if (inner > slice.End || text[open] != '[' || text[open + 1] != '[')
        {
            return false;
        }

        int close = text.IndexOf("]]", inner, StringComparison.Ordinal);
        if (close <= inner || close + 1 > slice.End)
        {
            return false;
        }

        ReadOnlySpan<char> content = text.AsSpan(inner, close - inner);
        if (content.ContainsAny('\n', '[', ']') || content.IsWhiteSpace())
        {
            return false;
        }

        int sourceStart = processor.GetSourcePosition(start, out int line, out int column);
        int bar = content.IndexOf('|');
        string? label = bar < 0 ? null : content.Slice(bar + 1).ToString();
        bool labelled = label is not null && !string.IsNullOrWhiteSpace(label);
        int targetLength = bar < 0 ? content.Length : bar;
        int textFrom = labelled ? inner + bar + 1 : inner;
        int textTo = labelled ? close : inner + targetLength;
        WikiTarget target = Split(content.Slice(0, targetLength), labelled ? label : null);
        SourceSpan span = new SourceSpan(sourceStart, sourceStart + (close + 1 - start));
        processor.Inline = embed
            ? new EmbedInline
            {
                Target = target,
                IsImage = ImageExtensions.Contains(Path.GetExtension(target.Path)),
                Span = span,
                Line = line,
                Column = column,
            }
            : new WikiLinkInline
            {
                Target = target,
                TextSpan = new SourceSpan(sourceStart + (textFrom - start), sourceStart + (textTo - start) - 1),
                Span = span,
                Line = line,
                Column = column,
            };
        slice.Start = close + 2;
        return true;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Splits a target as written into the note or file it names and the heading or block after <c>#</c>.
    /// </summary>
    /// <param name="written">The target as written, before any <c>|</c>.</param>
    /// <param name="label">The label, or <see langword="null"/> when there is none.</param>
    /// <returns>The target.</returns>
    private static WikiTarget Split(ReadOnlySpan<char> written, string? label)
    {
        string target = written.TrimEnd('\\').Trim().ToString();
        int hash = target.IndexOf('#', StringComparison.Ordinal);
        return new WikiTarget
        {
            Written = target,
            Path = (hash < 0 ? target : target.Substring(0, hash)).Trim(),
            Fragment = hash < 0 ? null : target.Substring(hash + 1).Trim(),
            Label = label?.Trim(),
        };
    }

    #endregion
}
