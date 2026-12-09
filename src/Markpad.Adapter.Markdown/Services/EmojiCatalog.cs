namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using Markdig.Extensions.Emoji;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Lists Markdig's emoji shortcodes, the table the pipeline renders with (<see cref="MarkdownPipelineFactory"/> uses
/// its emoji without smileys), so a suggested shortcode always renders.
/// </summary>
internal sealed class EmojiCatalog : IEmojiCatalog
{
    /// <summary>
    /// The shortcodes, read from Markdig's table the first time they are listed.
    /// </summary>
    private readonly Lazy<EmojiShortcode[]> _shortcodes = new Lazy<EmojiShortcode[]>(Read);

    #region Public Methods

    /// <inheritdoc/>
    public IReadOnlyList<EmojiShortcode> List()
    {
        return this._shortcodes.Value;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads Markdig's table of shortcodes, in the order of their codes.
    /// </summary>
    /// <returns>The shortcodes.</returns>
    private static EmojiShortcode[] Read()
    {
        return EmojiMapping.GetDefaultEmojiShortcodeToUnicode()
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new EmojiShortcode(pair.Key, pair.Value))
            .ToArray();
    }

    #endregion Private Methods
}
