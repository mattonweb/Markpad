namespace Markpad.Adapter.Markdown.Contracts;

using System.Collections.Generic;

/// <summary>
/// Lists the emoji shortcodes the renderer knows, so the editor can suggest exactly the ones a render turns into emoji
/// (PRD EDIT-13).
/// </summary>
public interface IEmojiCatalog
{
    /// <summary>
    /// Lists the shortcodes, in the order of their codes.
    /// </summary>
    /// <returns>The shortcodes.</returns>
    IReadOnlyList<EmojiShortcode> List();
}
