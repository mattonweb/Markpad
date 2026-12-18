namespace Markpad.Adapter.Spelling.Contracts;

using System;
using System.Linq;

/// <summary>
/// The language words are checked in, as a BCP 47 tag such as <c>en-US</c>: ASCII letters, digits and hyphens.
/// </summary>
public readonly record struct LanguageTag
{
    /// <summary>
    /// The longest tag accepted, which Windows' <c>LOCALE_NAME_MAX_LENGTH</c> allows with its terminator.
    /// </summary>
    private const int MostCharacters = 84;

    /// <summary>
    /// Initializes a new instance of the <see cref="LanguageTag"/> class.
    /// </summary>
    /// <param name="value">The tag.</param>
    /// <exception cref="ArgumentException">The tag is empty, too long, or holds another character.</exception>
    public LanguageTag(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > MostCharacters || !value.All(IsTagCharacter))
        {
            throw new ArgumentException("A language tag holds only ASCII letters, digits and hyphens.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the tag.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Gets whether a character may appear in a tag.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for an ASCII letter or digit, or a hyphen.</returns>
    private static bool IsTagCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character == '-';
    }
}
