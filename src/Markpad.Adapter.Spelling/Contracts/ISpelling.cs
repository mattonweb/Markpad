namespace Markpad.Adapter.Spelling.Contracts;

/// <summary>
/// Windows' spell checker, the one WebView2 underlines words with, in the language Markpad was given (PRD EDIT-15).
/// When Windows has no checker for that language, every word is correct and none can be added.
/// </summary>
public interface ISpelling
{
    /// <summary>
    /// Says whether a word is misspelled and what to write instead.
    /// </summary>
    /// <param name="word">The word.</param>
    /// <returns>
    /// The advice: <see cref="SpellingAdvice.Correct"/> when the word is correct or no checker is available.
    /// </returns>
    SpellingAdvice Advise(SpelledWord word);

    /// <summary>
    /// Says whether a word is misspelled, without the suggestions <see cref="Advise"/> looks up, for underlining.
    /// </summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether it is; <see langword="false"/> when no checker is available.</returns>
    bool IsMisspelled(SpelledWord word);

    /// <summary>
    /// Adds a word to the user's dictionary for the language, which Windows keeps for every program that checks
    /// spelling, so the word is correct from now on.
    /// </summary>
    /// <param name="word">The word.</param>
    /// <returns>Whether the word was added.</returns>
    bool Add(SpelledWord word);
}
