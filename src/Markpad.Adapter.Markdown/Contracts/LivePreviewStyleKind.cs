namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The styles Live Preview gives text (PRD LIVE-2).
/// </summary>
public enum LivePreviewStyleKind
{
    /// <summary>
    /// A level 1 heading, over the whole heading.
    /// </summary>
    Heading1,

    /// <summary>
    /// A level 2 heading.
    /// </summary>
    Heading2,

    /// <summary>
    /// A level 3 heading.
    /// </summary>
    Heading3,

    /// <summary>
    /// A level 4 heading.
    /// </summary>
    Heading4,

    /// <summary>
    /// A level 5 heading.
    /// </summary>
    Heading5,

    /// <summary>
    /// A level 6 heading.
    /// </summary>
    Heading6,

    /// <summary>
    /// Strong emphasis, written <c>**text**</c> or <c>__text__</c>.
    /// </summary>
    Bold,

    /// <summary>
    /// Emphasis, written <c>*text*</c> or <c>_text_</c>.
    /// </summary>
    Italic,

    /// <summary>
    /// Struck-through text, written <c>~~text~~</c>.
    /// </summary>
    Strikethrough,

    /// <summary>
    /// Highlighted text, written <c>==text==</c>.
    /// </summary>
    Highlight,

    /// <summary>
    /// Inline code, with its backticks.
    /// </summary>
    InlineCode,

    /// <summary>
    /// A link's text. The entry carries the address.
    /// </summary>
    Link,

    /// <summary>
    /// A wikilink's text whose target was found (PRD OBS-1). The entry carries the address.
    /// </summary>
    WikiLink,

    /// <summary>
    /// A wikilink's text whose target was not found. The entry carries the address, which leads nowhere.
    /// </summary>
    UnresolvedLink,

    /// <summary>
    /// A tag, written <c>#tag</c>, with its <c>#</c> (PRD OBS-8).
    /// </summary>
    Tag,

    /// <summary>
    /// The number of an item in a numbered list.
    /// </summary>
    ListNumber,

    /// <summary>
    /// A quote, over every line of it. The page styles whole lines.
    /// </summary>
    Quote,

    /// <summary>
    /// A callout, such as <c>&gt; [!tip]</c>, over every line of it. The page styles whole lines, in the colors of
    /// the callout's kind, which the entry carries (PRD OBS-4).
    /// </summary>
    Callout,

    /// <summary>
    /// A callout's own title, written after its kind, as in <c>&gt; [!tip] Water early</c>.
    /// </summary>
    CalloutTitle,
}
