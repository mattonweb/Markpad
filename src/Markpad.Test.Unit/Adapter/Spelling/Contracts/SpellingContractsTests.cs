namespace Markpad.Test.Unit.Adapter.Spelling.Contracts;

using System;
using Markpad.Adapter.Spelling.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the values <see cref="SpelledWord"/> and <see cref="LanguageTag"/> accept.
/// </summary>
[TestClass]
public sealed class SpellingContractsTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a word with letters, an apostrophe or a hyphen is accepted as written.
    /// </summary>
    /// <param name="value">The word.</param>
    [TestMethod]
    [DataRow("tomatoe")]
    [DataRow("gardener's")]
    [DataRow("well-rotted")]
    [DataRow("Gärtnerei")]
    public void SpelledWord_OneWord_KeepsIt(string value)
    {
        // Act (When)
        SpelledWord word = new SpelledWord(value);

        // Assert (Then)
        Assert.AreEqual(value, word.Value, "The word should be kept as written.");
    }

    /// <summary>
    /// Unit test to verify that an empty word, one with white space, and one too long to be a word are refused.
    /// </summary>
    /// <param name="value">The word.</param>
    [TestMethod]
    [DataRow("")]
    [DataRow("seed packet")]
    [DataRow("seed\tpacket")]
    [DataRow("compost\n")]
    public void SpelledWord_NotOneWord_Throws(string value)
    {
        // Act (When) and Assert (Then)
        Assert.ThrowsExactly<ArgumentException>(
            () => new SpelledWord(value),
            "Only one word should be accepted.");
    }

    /// <summary>
    /// Unit test to verify that a word longer than the most a word may hold is refused.
    /// </summary>
    [TestMethod]
    public void SpelledWord_TooLong_Throws()
    {
        // Arrange (Given)
        string value = new string('a', SpelledWord.MostCharacters + 1);

        // Act (When) and Assert (Then)
        Assert.ThrowsExactly<ArgumentException>(
            () => new SpelledWord(value),
            "A word longer than the most should be refused.");
    }

    /// <summary>
    /// Unit test to verify that a language tag of letters, digits and hyphens is accepted, and any other is refused.
    /// </summary>
    /// <param name="value">The tag.</param>
    /// <param name="accepted">Whether it should be accepted.</param>
    [TestMethod]
    [DataRow("en-US", true)]
    [DataRow("de", true)]
    [DataRow("es-419", true)]
    [DataRow(" ", false)]
    [DataRow("en_US", false)]
    [DataRow("en US", false)]
    public void LanguageTag_Value_AcceptedOnlyWhenATag(string value, bool accepted)
    {
        // Act (When)
        bool made = Make(value);

        // Assert (Then)
        Assert.AreEqual(accepted, made, "Only letters, digits and hyphens should make a tag.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Tries to make a language tag.
    /// </summary>
    /// <param name="value">The tag.</param>
    /// <returns>Whether it was made.</returns>
    private static bool Make(string value)
    {
        try
        {
            return new LanguageTag(value).Value == value;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    #endregion Private Methods
}
