namespace Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// How a front matter list is written.
/// </summary>
internal enum ListStyle
{
    /// <summary>
    /// One item a line, each after a dash, as YAML's block sequences are.
    /// </summary>
    Lines,

    /// <summary>
    /// In brackets, with commas between the items, as YAML's flow sequences and TOML's arrays are.
    /// </summary>
    Brackets,
}
