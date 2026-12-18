namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System.Linq;
using System.Text.Json;
using Markpad.Adapter.Spelling.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the spelling messages between the page and the host (PRD EDIT-15): the page's
/// request and Add to dictionary, as <see cref="PageMessageReader"/> reads them, and the answer, as
/// <see cref="HostMessageWriter"/> writes it.
/// </summary>
[TestClass]
public sealed class SpellingMessagesTests
{
    /// <summary>
    /// The start of every script the host writes, before the message's JSON.
    /// </summary>
    private const string CallStart = "window.markpad.receive(";

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a request for a word's spelling advice is read with the word and its number.
    /// </summary>
    [TestMethod]
    public void Read_CheckWord_ReadsWordAndRequest()
    {
        // Arrange (Given)
        string body = "{\"type\":\"checkWord\",\"word\":\"tomatoe\",\"request\":7}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        SpellingRequested request = Assert.IsInstanceOfType<SpellingRequested>(
            message,
            "The message should be a request for spelling advice.");
        Assert.AreEqual(new SpelledWord("tomatoe"), request.Word, "The word should arrive as the page spelled it.");
        Assert.AreEqual(new SpellingRequest(7), request.Request, "The request's number should be kept.");
    }

    /// <summary>
    /// Unit test to verify that a request whose word is empty or holds white space is dropped, since it is not one
    /// word.
    /// </summary>
    /// <param name="word">The word, as JSON writes it.</param>
    [TestMethod]
    [DataRow("")]
    [DataRow("seed packet")]
    [DataRow("seed\\npacket")]
    public void Read_CheckWordNotOneWord_IsDropped(string word)
    {
        // Arrange (Given)
        string body = "{\"type\":\"checkWord\",\"word\":\"" + word + "\",\"request\":1}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.IsNull(message, "A request that is not for one word should be dropped.");
    }

    /// <summary>
    /// Unit test to verify that a request to check the words in view is read with its words, in order, and its number.
    /// </summary>
    [TestMethod]
    public void Read_CheckWords_ReadsWordsAndRequest()
    {
        // Arrange (Given)
        string body = "{\"type\":\"checkWords\",\"words\":[\"Sow\",\"tomatoe\"],\"request\":5}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        WordsCheckRequested request = Assert.IsInstanceOfType<WordsCheckRequested>(
            message,
            "The message should be a request to check words.");
        CollectionAssert.AreEqual(
            new[] { new SpelledWord("Sow"), new SpelledWord("tomatoe") },
            request.Words.ToArray(),
            "The words should arrive in order.");
        Assert.AreEqual(new SpellingRequest(5), request.Request, "The request's number should be kept.");
    }

    /// <summary>
    /// Unit test to verify that a request to check more words than one request may hold is dropped.
    /// </summary>
    [TestMethod]
    public void Read_CheckWordsTooMany_IsDropped()
    {
        // Arrange (Given)
        string words = string.Join(',', Enumerable.Repeat("\"seed\"", WordsCheckRequested.MostWords + 1));
        string body = "{\"type\":\"checkWords\",\"words\":[" + words + "],\"request\":0}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        Assert.IsNull(message, "A request for too many words should be dropped.");
    }

    /// <summary>
    /// Unit test to verify that the answer to a request to check words carries its request and the misspelled words.
    /// </summary>
    [TestMethod]
    public void MisspelledWords_Words_CarriesRequestAndWords()
    {
        // Act (When)
        string script = HostMessageWriter.MisspelledWords(new SpellingRequest(6), [new SpelledWord("tomatoe")]);

        // Assert (Then)
        using JsonDocument document = Parse(script);
        JsonElement message = document.RootElement;
        Assert.AreEqual(
            "misspelledWords",
            message.GetProperty("type").GetString(),
            "The type should be misspelledWords.");
        Assert.AreEqual(6, message.GetProperty("request").GetInt32(), "The answer should carry its request.");
        CollectionAssert.AreEqual(
            new[] { "tomatoe" },
            message.GetProperty("words").EnumerateArray().Select(word => word.GetString()).ToArray(),
            "The misspelled words should arrive.");
    }

    /// <summary>
    /// Unit test to verify that Add to dictionary is read with its word.
    /// </summary>
    [TestMethod]
    public void Read_AddWord_ReadsWord()
    {
        // Arrange (Given)
        string body = "{\"type\":\"addWord\",\"word\":\"Brassica\"}";

        // Act (When)
        PageMessage? message = PageMessageReader.Read(body);

        // Assert (Then)
        DictionaryAddRequested added = Assert.IsInstanceOfType<DictionaryAddRequested>(
            message,
            "The message should be Add to dictionary.");
        Assert.AreEqual(new SpelledWord("Brassica"), added.Word, "The word should arrive as the page spelled it.");
    }

    /// <summary>
    /// Unit test to verify that the answer for a misspelled word carries its request, that it is misspelled, and the
    /// suggestions in the checker's order.
    /// </summary>
    [TestMethod]
    public void Spelling_Misspelled_CarriesRequestAndSuggestionsInOrder()
    {
        // Arrange (Given)
        SpellingAdvice advice = new SpellingAdvice
        {
            Misspelled = true,
            Suggestions = [new SpelledWord("tomato"), new SpelledWord("tomatoes")],
        };

        // Act (When)
        string script = HostMessageWriter.Spelling(new SpellingRequest(3), advice);

        // Assert (Then)
        using JsonDocument document = Parse(script);
        JsonElement message = document.RootElement;
        Assert.AreEqual("spelling", message.GetProperty("type").GetString(), "The type should be spelling.");
        Assert.AreEqual(3, message.GetProperty("request").GetInt32(), "The answer should carry its request.");
        Assert.IsTrue(message.GetProperty("misspelled").GetBoolean(), "The word should be misspelled.");
        CollectionAssert.AreEqual(
            new[] { "tomato", "tomatoes" },
            message.GetProperty("suggestions").EnumerateArray().Select(word => word.GetString()).ToArray(),
            "The suggestions should arrive in the checker's order.");
    }

    /// <summary>
    /// Unit test to verify that the answer for a correct word says so and suggests nothing.
    /// </summary>
    [TestMethod]
    public void Spelling_Correct_IsNotMisspelledAndSuggestsNothing()
    {
        // Act (When)
        string script = HostMessageWriter.Spelling(new SpellingRequest(0), SpellingAdvice.Correct);

        // Assert (Then)
        using JsonDocument document = Parse(script);
        JsonElement message = document.RootElement;
        Assert.IsFalse(message.GetProperty("misspelled").GetBoolean(), "The word should be correct.");
        Assert.AreEqual(0, message.GetProperty("suggestions").GetArrayLength(), "Nothing should be suggested.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Parses the message a script delivers.
    /// </summary>
    /// <param name="script">The script.</param>
    /// <returns>The message's JSON.</returns>
    private static JsonDocument Parse(string script)
    {
        Assert.StartsWith(CallStart, script, "The script should deliver a message to the page.");
        return JsonDocument.Parse(script[CallStart.Length..^2]);
    }

    #endregion Private Methods
}
