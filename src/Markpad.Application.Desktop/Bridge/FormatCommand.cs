namespace Markpad.Application.Desktop.Bridge;

/// <summary>
/// The formatting commands the toolbar sends the page, which runs them on the editor (PRD LIVE-7, docs/SDD.md section
/// 4.4). The page's <c>formatting.ts</c> names the same commands in camel case.
/// </summary>
internal enum FormatCommand
{
    /// <summary>
    /// Makes the selection or the word at the cursor bold, or plain again.
    /// </summary>
    Bold,

    /// <summary>
    /// Makes the selection or the word at the cursor italic, or plain again.
    /// </summary>
    Italic,

    /// <summary>
    /// Marks the selection or the word at the cursor as inline code, or plain again.
    /// </summary>
    Code,

    /// <summary>
    /// Makes the selected lines level 1 headings.
    /// </summary>
    Heading1,

    /// <summary>
    /// Makes the selected lines level 2 headings.
    /// </summary>
    Heading2,

    /// <summary>
    /// Makes the selected lines level 3 headings.
    /// </summary>
    Heading3,

    /// <summary>
    /// Makes the selected lines level 4 headings.
    /// </summary>
    Heading4,

    /// <summary>
    /// Makes the selected lines level 5 headings.
    /// </summary>
    Heading5,

    /// <summary>
    /// Makes the selected lines level 6 headings.
    /// </summary>
    Heading6,

    /// <summary>
    /// Makes the selected lines plain paragraphs.
    /// </summary>
    Paragraph,

    /// <summary>
    /// Makes the selected lines a bullet list, or plain lines again.
    /// </summary>
    BulletList,

    /// <summary>
    /// Makes the selected lines a numbered list, or plain lines again.
    /// </summary>
    NumberedList,

    /// <summary>
    /// Makes the selected lines a task list, or plain lines again.
    /// </summary>
    TaskList,

    /// <summary>
    /// Quotes the selected lines, or unquotes them.
    /// </summary>
    Quote,

    /// <summary>
    /// Makes the selection or the word at the cursor a link, with its address selected.
    /// </summary>
    Link,

    /// <summary>
    /// Inserts an image, with its path selected.
    /// </summary>
    Image,

    /// <summary>
    /// Inserts a table after the cursor's line.
    /// </summary>
    Table,

    /// <summary>
    /// Fences the selected lines as a code block, or inserts an empty one.
    /// </summary>
    CodeBlock,
}
