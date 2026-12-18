namespace Markpad.Adapter.Spelling.Contracts;

using System;
using System.Linq;

/// <summary>
/// One word, as the document spells it: the word a right-click is on, a suggestion for it, or a word added to the
/// dictionary. It holds no white space.
/// </summary>
public readonly record struct SpelledWord
{
    /// <summary>
    /// The longest word accepted. A longer one is not a word a person would check.
    /// </summary>
    public const int MostCharacters = 100;

    /// <summary>
    /// Initializes a new instance of the <see cref="SpelledWord"/> class.
    /// </summary>
    /// <param name="value">The word.</param>
    /// <exception cref="ArgumentException">The word is empty, too long, or holds white space.</exception>
    public SpelledWord(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        if (value.Length > MostCharacters || value.Any(char.IsWhiteSpace))
        {
            throw new ArgumentException("A word holds at most 100 characters and no white space.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the word.
    /// </summary>
    public string Value { get; }
}
