namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// One emoji shortcode the renderer turns into its emoji, such as <c>:seedling:</c> into the seedling.
/// </summary>
public readonly record struct EmojiShortcode
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EmojiShortcode"/> class.
    /// </summary>
    /// <param name="code">The shortcode with its colons, such as <c>:seedling:</c>.</param>
    /// <param name="emoji">The emoji it stands for.</param>
    public EmojiShortcode(string code, string emoji)
    {
        ArgumentException.ThrowIfNullOrEmpty(code);
        ArgumentException.ThrowIfNullOrEmpty(emoji);
        this.Code = code;
        this.Emoji = emoji;
    }

    /// <summary>
    /// Gets the shortcode with its colons.
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Gets the emoji.
    /// </summary>
    public string Emoji { get; }
}
