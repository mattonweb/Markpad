namespace Markpad.Adapter.Settings.Contracts;

using System;
using System.Linq;

/// <summary>
/// The font family the editor uses in Source and plain-text modes, as a CSS font list such as
/// <c>'Cascadia Code', monospace</c>: the <c>editorFontFamily</c> setting (PRD UI-4). Empty means the page's own,
/// Consolas.
/// </summary>
public readonly record struct EditorFontFamily
{
    /// <summary>
    /// The default: the page's own font.
    /// </summary>
    public static readonly EditorFontFamily Default = new EditorFontFamily(string.Empty);

    /// <summary>
    /// The longest font list accepted.
    /// </summary>
    private const int MostCharacters = 200;

    /// <summary>
    /// Initializes a new instance of the <see cref="EditorFontFamily"/> class.
    /// </summary>
    /// <param name="value">The font list, or an empty string for the page's own font.</param>
    /// <exception cref="ArgumentException">
    /// The list is too long, or holds a control character or one of <c>;{}&lt;&gt;\</c>, which a CSS font list never
    /// needs.
    /// </exception>
    public EditorFontFamily(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length > MostCharacters || value.Any(static c => char.IsControl(c) || ";{}<>\\".Contains(c)))
        {
            throw new ArgumentException("The value must be a CSS font list.", nameof(value));
        }

        this.Value = value.Trim();
    }

    /// <summary>
    /// Gets the font list, or an empty string for the page's own font.
    /// </summary>
    public string Value { get; }
}
