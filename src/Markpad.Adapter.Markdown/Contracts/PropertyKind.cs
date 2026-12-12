namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The type a front matter property's value is read as, which decides how it is drawn: Obsidian's property types,
/// detected from the value as Obsidian's Automatic type does.
/// </summary>
public enum PropertyKind
{
    /// <summary>
    /// Text, and any value that is none of the others, such as a nested mapping shown as its source.
    /// </summary>
    Text,

    /// <summary>
    /// A list, however many items it holds.
    /// </summary>
    List,

    /// <summary>
    /// A number.
    /// </summary>
    Number,

    /// <summary>
    /// <c>true</c> or <c>false</c>, drawn as a checkbox.
    /// </summary>
    Checkbox,

    /// <summary>
    /// A date with no time, such as <c>2026-03-14</c>.
    /// </summary>
    Date,

    /// <summary>
    /// A date and a time, such as <c>2026-03-14T09:30</c>.
    /// </summary>
    DateTime,
}
