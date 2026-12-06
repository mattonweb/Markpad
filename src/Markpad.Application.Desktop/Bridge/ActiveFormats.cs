namespace Markpad.Application.Desktop.Bridge;

using System;

/// <summary>
/// The formats the cursor is in, which the toolbar shows as on: the inline formats it sits inside, and the format of
/// the line it is on.
/// </summary>
[Flags]
internal enum ActiveFormats
{
    /// <summary>
    /// No format.
    /// </summary>
    None = 0,

    /// <summary>
    /// Bold text.
    /// </summary>
    Bold = 1,

    /// <summary>
    /// Italic text.
    /// </summary>
    Italic = 2,

    /// <summary>
    /// Inline code.
    /// </summary>
    Code = 4,

    /// <summary>
    /// An item of a bullet list.
    /// </summary>
    BulletList = 8,

    /// <summary>
    /// An item of a numbered list.
    /// </summary>
    NumberedList = 16,

    /// <summary>
    /// A task.
    /// </summary>
    TaskList = 32,

    /// <summary>
    /// A quote.
    /// </summary>
    Quote = 64,
}
