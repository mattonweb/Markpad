namespace Markpad.Test.Unit.Application.Desktop.Bridge;

using System.Linq;
using System.Text.Json;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the emoji message <see cref="HostMessageWriter"/> writes, which the editor
/// suggests shortcodes from.
/// </summary>
[TestClass]
public sealed class HostMessageWriterEmojiTests
{
    /// <summary>
    /// The call every script makes, before its message.
    /// </summary>
    private const string CallStart = "window.markpad.receive(";

    #region Public Methods

    /// <summary>
    /// Unit test to verify that an emoji message carries each shortcode as its code and emoji in a pair, in order.
    /// </summary>
    [TestMethod]
    public void Emoji_Shortcodes_CarriesCodeAndEmojiPairs()
    {
        // Arrange (Given)
        EmojiShortcode[] shortcodes =
        [
            new EmojiShortcode(":seedling:", "\U0001F331"),
            new EmojiShortcode(":sunflower:", "\U0001F33B"),
        ];

        // Act (When)
        string script = HostMessageWriter.Emoji(shortcodes);

        // Assert (Then)
        StringAssert.StartsWith(script, CallStart, "The script should only call the page's receiver.");
        string json = script.Substring(CallStart.Length, script.Length - CallStart.Length - 2);
        using (JsonDocument message = JsonDocument.Parse(json))
        {
            JsonElement root = message.RootElement;
            Assert.AreEqual("emoji", root.GetProperty("type").GetString(), "The message should be emoji.");
            CollectionAssert.AreEqual(
                new[] { ":seedling: \U0001F331", ":sunflower: \U0001F33B" },
                root.GetProperty("emoji").EnumerateArray()
                    .Select(pair => pair[0].GetString() + " " + pair[1].GetString())
                    .ToArray(),
                "Each shortcode should arrive as its code and emoji, in order.");
        }
    }

    #endregion Public Methods
}
