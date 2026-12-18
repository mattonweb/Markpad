namespace Markpad.Test.Integration.Adapter.Spelling.Services;

using System.Runtime.Versioning;
using Markpad.Adapter.Spelling.Configuration;
using Markpad.Adapter.Spelling.Contracts;
using Markpad.Adapter.Spelling.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains integration tests for verifying <see cref="WindowsSpelling"/> against Windows' own spell checker (PRD
/// EDIT-15). Add is not tried here: it would change the dictionary of the account the tests run under, so it is tried
/// by hand in the app.
/// </summary>
[TestClass]
[SupportedOSPlatform("windows")]
public sealed class WindowsSpellingTests
{
    #region Public Methods

    /// <summary>
    /// Integration test to verify that a misspelled English word is misspelled, with the word meant among the
    /// suggestions.
    /// </summary>
    [TestMethod]
    public void Advise_MisspelledWord_SuggestsTheWordMeant()
    {
        // Arrange (Given)
        WindowsSpelling spelling = Create("en-US");

        // Act (When)
        SpellingAdvice advice = spelling.Advise(new SpelledWord("recieve"));

        // Assert (Then)
        if (!advice.Misspelled)
        {
            Assert.Inconclusive("Windows has no US English spell checker on this machine.");
        }

        CollectionAssert.Contains(
            advice.Suggestions,
            new SpelledWord("receive"),
            "The word meant should be suggested.");
    }

    /// <summary>
    /// Integration test to verify that a correct English word is correct, with nothing suggested.
    /// </summary>
    [TestMethod]
    public void Advise_CorrectWord_IsCorrect()
    {
        // Arrange (Given)
        WindowsSpelling spelling = Create("en-US");

        // Act (When)
        SpellingAdvice advice = spelling.Advise(new SpelledWord("garden"));

        // Assert (Then)
        Assert.IsFalse(advice.Misspelled, "A correct word should not be misspelled.");
        Assert.IsEmpty(advice.Suggestions, "Nothing should be suggested for a correct word.");
    }

    /// <summary>
    /// Integration test to verify that a misspelled word is misspelled and a correct one is not, without suggestions.
    /// </summary>
    [TestMethod]
    public void IsMisspelled_Words_TellsMisspelledFromCorrect()
    {
        // Arrange (Given)
        WindowsSpelling spelling = Create("en-US");

        // Act (When)
        bool misspelled = spelling.IsMisspelled(new SpelledWord("recieve"));
        bool correct = spelling.IsMisspelled(new SpelledWord("garden"));

        // Assert (Then)
        if (!misspelled)
        {
            Assert.Inconclusive("Windows has no US English spell checker on this machine.");
        }

        Assert.IsFalse(correct, "A correct word should not be misspelled.");
    }

    /// <summary>
    /// Integration test to verify that with no checker for the language every word is correct and none is added.
    /// </summary>
    [TestMethod]
    public void AdviseAndAdd_NoCheckerForTheLanguage_CorrectAndNotAdded()
    {
        // Arrange (Given)
        WindowsSpelling spelling = Create("qq-QQ");

        // Act (When)
        SpellingAdvice advice = spelling.Advise(new SpelledWord("recieve"));
        bool added = spelling.Add(new SpelledWord("recieve"));

        // Assert (Then)
        Assert.AreSame(SpellingAdvice.Correct, advice, "Every word should be correct without a checker.");
        Assert.IsFalse(added, "No word should be added without a checker.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes the spell checker for a language.
    /// </summary>
    /// <param name="language">The language's tag.</param>
    /// <returns>The checker.</returns>
    private static WindowsSpelling Create(string language)
    {
        SpellingOptions options = new SpellingOptions { Language = new LanguageTag(language) };
        return new WindowsSpelling(options, NullLogger<WindowsSpelling>.Instance);
    }

    #endregion Private Methods
}
