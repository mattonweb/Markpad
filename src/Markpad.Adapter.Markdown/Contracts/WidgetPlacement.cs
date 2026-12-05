namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// How a Live Preview widget sits in the text.
/// </summary>
public enum WidgetPlacement
{
    /// <summary>
    /// The widget replaces whole lines, as a table or a diagram does.
    /// </summary>
    Block,

    /// <summary>
    /// The widget sits inside a line, as an image or inline math does.
    /// </summary>
    Inline,
}
