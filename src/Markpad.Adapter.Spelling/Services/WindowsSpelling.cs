namespace Markpad.Adapter.Spelling.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;
using Markpad.Adapter.Spelling.Configuration;
using Markpad.Adapter.Spelling.Contracts;
using Microsoft.Extensions.Logging;

/// <summary>
/// Checks words with Windows' spell checker, through COM (PRD EDIT-15, docs/SDD.md section 12.31). WebView2 underlines
/// words with the same checker, so a word it underlines is one this calls misspelled. The checker is made the first
/// time a word is checked; when Windows has none for the language, every word is correct.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsSpelling : ISpelling
{
    /// <summary>
    /// <c>CLSID_SpellCheckerFactory</c>.
    /// </summary>
    private static readonly Guid FactoryClass = new Guid("7AB36653-1796-484B-BDFA-E74F1DB7C1DC");

    /// <summary>
    /// Writes why the checker could not be made or failed.
    /// </summary>
    private readonly ILogger<WindowsSpelling> _logger;

    /// <summary>
    /// The checker for the language, made when first asked for; <see langword="null"/> when Windows has none.
    /// </summary>
    private readonly Lazy<ISpellChecker?> _checker;

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowsSpelling"/> class.
    /// </summary>
    /// <param name="options">The language words are checked in.</param>
    /// <param name="logger">Writes why the checker could not be made or failed.</param>
    public WindowsSpelling(SpellingOptions options, ILogger<WindowsSpelling> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        this._logger = logger;
        this._checker = new Lazy<ISpellChecker?>(() => this.Create(options.Language));
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public SpellingAdvice Advise(SpelledWord word)
    {
        if (this._checker.Value is not { } checker)
        {
            return SpellingAdvice.Correct;
        }

        try
        {
            return AdviceFrom(checker, word);
        }
        catch (Exception exception) when (exception is COMException or ArgumentException)
        {
            this._logger.LogWarning(exception, "Windows' spell checker could not check a word.");
            return SpellingAdvice.Correct;
        }
    }

    /// <inheritdoc/>
    public bool IsMisspelled(SpelledWord word)
    {
        if (this._checker.Value is not { } checker)
        {
            return false;
        }

        try
        {
            return HasError(checker, word);
        }
        catch (COMException exception)
        {
            this._logger.LogWarning(exception, "Windows' spell checker could not check a word.");
            return false;
        }
    }

    /// <inheritdoc/>
    public bool Add(SpelledWord word)
    {
        if (this._checker.Value is not { } checker)
        {
            return false;
        }

        try
        {
            checker.Add(word.Value);
            return true;
        }
        catch (COMException exception)
        {
            this._logger.LogWarning(exception, "Windows' spell checker could not add a word to the dictionary.");
            return false;
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Asks the checker about a word: whether <c>Check</c> finds an error in it, and if so what <c>Suggest</c> offers.
    /// </summary>
    /// <param name="checker">The checker.</param>
    /// <param name="word">The word.</param>
    /// <returns>The advice.</returns>
    /// <exception cref="COMException">The checker failed.</exception>
    /// <exception cref="ArgumentException">The checker suggested something that is not a word.</exception>
    private static SpellingAdvice AdviceFrom(ISpellChecker checker, SpelledWord word)
    {
        if (!HasError(checker, word))
        {
            return SpellingAdvice.Correct;
        }

        checker.Suggest(word.Value, out IEnumString suggestions);
        try
        {
            return new SpellingAdvice { Misspelled = true, Suggestions = [.. WordsOf(suggestions).Distinct()] };
        }
        finally
        {
            if (suggestions is not null)
            {
                Marshal.FinalReleaseComObject(suggestions);
            }
        }
    }

    /// <summary>
    /// Tells whether the checker finds an error in a word.
    /// </summary>
    /// <param name="checker">The checker.</param>
    /// <param name="word">The word.</param>
    /// <returns>Whether it does.</returns>
    /// <exception cref="COMException">The checker failed.</exception>
    private static bool HasError(ISpellChecker checker, SpelledWord word)
    {
        checker.Check(word.Value, out IEnumSpellingError errors);
        try
        {
            int found = errors.Next(out IntPtr error);
            Marshal.ThrowExceptionForHR(found);
            if (error != IntPtr.Zero)
            {
                _ = Marshal.Release(error);
            }

            return found == 0;
        }
        finally
        {
            Marshal.FinalReleaseComObject(errors);
        }
    }

    /// <summary>
    /// Reads the suggestions, skipping any that are not one word, such as a phrase.
    /// </summary>
    /// <param name="suggestions">The suggestions.</param>
    /// <returns>The words, best first.</returns>
    private static IEnumerable<SpelledWord> WordsOf(IEnumString suggestions)
    {
        string[] next = new string[1];
        while (suggestions.Next(1, next, IntPtr.Zero) == 0)
        {
            string suggestion = next[0];
            if (IsWord(suggestion))
            {
                yield return new SpelledWord(suggestion);
            }
        }
    }

    /// <summary>
    /// Tells whether a suggestion is one word that a <see cref="SpelledWord"/> can hold.
    /// </summary>
    /// <param name="suggestion">The suggestion.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsWord(string? suggestion)
    {
        return suggestion is { Length: > 0 and <= SpelledWord.MostCharacters } && !suggestion.Any(char.IsWhiteSpace);
    }

    /// <summary>
    /// Makes the checker for a language.
    /// </summary>
    /// <param name="language">The language.</param>
    /// <returns>The checker, or <see langword="null"/> when Windows has none for the language.</returns>
    private ISpellChecker? Create(LanguageTag language)
    {
        try
        {
            Type type = Type.GetTypeFromCLSID(FactoryClass, throwOnError: true)
                ?? throw new TypeLoadException("Windows has no spell checker factory.");
            ISpellCheckerFactory factory = Activator.CreateInstance(type) as ISpellCheckerFactory
                ?? throw new InvalidCastException("Windows' spell checker factory is not an ISpellCheckerFactory.");
            factory.IsSupported(language.Value, out int supported);
            if (supported == 0)
            {
                this._logger.LogInformation("Windows has no spell checker for {Language}.", language.Value);
                return null;
            }

            factory.CreateSpellChecker(language.Value, out ISpellChecker checker);
            return checker;
        }
        catch (Exception exception) when (exception is COMException or InvalidCastException or TypeLoadException)
        {
            this._logger.LogWarning(
                exception,
                "Windows' spell checker could not be made for {Language}.",
                language.Value);
            return null;
        }
    }

    #endregion
}
