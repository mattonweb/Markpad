namespace Markpad.Adapter.Spelling.Contracts;

using System.Collections.Immutable;

/// <summary>
/// What the spell checker says of a word: whether it is misspelled, and the words it suggests instead, best first.
/// </summary>
public sealed record SpellingAdvice
{
    /// <summary>
    /// The advice for a word spelled correctly, or for any word when no spell checker is available.
    /// </summary>
    public static readonly SpellingAdvice Correct = new SpellingAdvice { Misspelled = false, Suggestions = [] };

    /// <summary>
    /// Gets a value indicating whether the word is misspelled.
    /// </summary>
    required public bool Misspelled { get; init; }

    /// <summary>
    /// Gets the words suggested instead, best first; none for a correct word, and possibly none for a misspelled one.
    /// </summary>
    required public ImmutableArray<SpelledWord> Suggestions { get; init; }
}
