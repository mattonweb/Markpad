namespace Markpad.Adapter.Markdown.DTOs;

using System;

/// <summary>
/// The inline formatting already open around pasted text, so an element inside bold text does not open bold again.
/// </summary>
[Flags]
internal enum InlineMarks
{
    /// <summary>
    /// No formatting is open.
    /// </summary>
    None = 0,

    /// <summary>
    /// Strong emphasis, written <c>**</c>.
    /// </summary>
    Strong = 1,

    /// <summary>
    /// Emphasis, written <c>*</c>.
    /// </summary>
    Emphasis = 2,

    /// <summary>
    /// Strikethrough, written <c>~~</c>.
    /// </summary>
    Strike = 4,

    /// <summary>
    /// A link, which cannot hold another.
    /// </summary>
    Link = 8,
}
