namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Spelling.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="SpellingAdviser"/> class (PRD EDIT-15).
/// </summary>
[TestClass]
public sealed class SpellingAdviserTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a request is answered with the checker's advice for its word, under its number.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task AnswerAsync_Request_SendsTheCheckersAdvice()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        FakeSpelling spelling = new FakeSpelling();
        SpellingAdviser adviser = new SpellingAdviser(page, spelling);
        SpellingRequested request = new SpellingRequested
        {
            Word = new SpelledWord("tomatoe"),
            Request = new SpellingRequest(4),
        };

        // Act (When)
        await adviser.AnswerAsync(request);

        // Assert (Then)
        Assert.HasCount(1, page.Spellings, "One answer should be sent.");
        Assert.AreEqual(new SpellingRequest(4), page.Spellings[0].Request, "The answer should carry its request.");
        Assert.AreSame(FakeSpelling.Tomato, page.Spellings[0].Advice, "The answer should be the checker's advice.");
    }

    /// <summary>
    /// Unit test to verify that a request to check the words in view is answered with the misspelled ones, in order.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task AnswerAsync_WordsCheck_SendsTheMisspelledOnes()
    {
        // Arrange (Given)
        RecordingPage page = new RecordingPage();
        SpellingAdviser adviser = new SpellingAdviser(page, new FakeSpelling());
        WordsCheckRequested request = new WordsCheckRequested
        {
            Words = [new SpelledWord("tomatoe"), new SpelledWord("seeds"), new SpelledWord("potatoe")],
            Request = new SpellingRequest(2),
        };

        // Act (When)
        await adviser.AnswerAsync(request);

        // Assert (Then)
        Assert.HasCount(1, page.Misspellings, "One answer should be sent.");
        Assert.AreEqual(new SpellingRequest(2), page.Misspellings[0].Request, "The answer should carry its request.");
        CollectionAssert.AreEqual(
            new[] { new SpelledWord("tomatoe"), new SpelledWord("potatoe") },
            page.Misspellings[0].Misspelled.ToArray(),
            "Only the misspelled words should be sent, in order.");
    }

    /// <summary>
    /// Unit test to verify that Add to dictionary adds its word through the checker.
    /// </summary>
    [TestMethod]
    public void Add_Word_AddsItToTheDictionary()
    {
        // Arrange (Given)
        FakeSpelling spelling = new FakeSpelling();
        SpellingAdviser adviser = new SpellingAdviser(new RecordingPage(), spelling);

        // Act (When)
        adviser.Add(new DictionaryAddRequested { Word = new SpelledWord("Brassica") });

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { new SpelledWord("Brassica") },
            spelling.Added,
            "The word should be added to the dictionary.");
    }

    #endregion Public Methods

    #region Nested Types

    /// <summary>
    /// A spell checker that suggests tomato for every word, calls a word ending in e misspelled, and records the words
    /// added.
    /// </summary>
    private sealed class FakeSpelling : ISpelling
    {
        /// <summary>
        /// The advice for every word.
        /// </summary>
        public static readonly SpellingAdvice Tomato = new SpellingAdvice
        {
            Misspelled = true,
            Suggestions = [new SpelledWord("tomato")],
        };

        /// <summary>
        /// Gets the words added, in order.
        /// </summary>
        public List<SpelledWord> Added { get; } = [];

        /// <inheritdoc/>
        public SpellingAdvice Advise(SpelledWord word) => Tomato;

        /// <inheritdoc/>
        public bool IsMisspelled(SpelledWord word) => word.Value.EndsWith('e');

        /// <inheritdoc/>
        public bool Add(SpelledWord word)
        {
            this.Added.Add(word);
            return true;
        }
    }

    #endregion Nested Types
}
