namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using Markpad.Adapter.Markdown;
using Markpad.Adapter.Markdown.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the emoji shortcodes <see cref="IEmojiCatalog"/> lists, through the adapter's
/// registration, against what the renderer draws.
/// </summary>
[TestClass]
public sealed class EmojiCatalogTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that the catalog lists Markdig's shortcodes with their colons and emoji, in code order.
    /// </summary>
    [TestMethod]
    public void List_Default_GivesShortcodesInCodeOrder()
    {
        // Arrange (Given)
        using (ServiceProvider provider = new ServiceCollection().AddMarkdownAdapter().BuildServiceProvider())
        {
            IEmojiCatalog catalog = provider.GetRequiredService<IEmojiCatalog>();

            // Act (When)
            IReadOnlyList<EmojiShortcode> shortcodes = catalog.List();

            // Assert (Then)
            Assert.Contains(
                new EmojiShortcode(":seedling:", "\U0001F331"),
                shortcodes,
                "The seedling should be listed with its colons and emoji.");
            CollectionAssert.AreEqual(
                shortcodes.Select(shortcode => shortcode.Code).Order(StringComparer.Ordinal).ToArray(),
                shortcodes.Select(shortcode => shortcode.Code).ToArray(),
                "The shortcodes should be in the order of their codes.");
        }
    }

    /// <summary>
    /// Unit test to verify that every shortcode the catalog lists renders as its emoji, so a suggestion never stays text.
    /// </summary>
    [TestMethod]
    public void List_EveryShortcode_RendersAsItsEmoji()
    {
        // Arrange (Given)
        using (ServiceProvider provider = new ServiceCollection().AddMarkdownAdapter().BuildServiceProvider())
        {
            IReadOnlyList<EmojiShortcode> shortcodes = provider.GetRequiredService<IEmojiCatalog>().List();
            MarkdownSource source = new MarkdownSource(string.Join(' ', shortcodes.Select(shortcode => shortcode.Code)));

            // Act (When)
            RenderedDocument document = provider.GetRequiredService<IMarkdownRenderer>()
                .Render(source, null, MarkdownAdapterTestHost.Options);

            // Assert (Then)
            string[] unrendered = shortcodes
                .Where(shortcode => document.Body.Value.Contains(shortcode.Code, StringComparison.Ordinal))
                .Select(shortcode => shortcode.Code)
                .ToArray();
            Assert.IsEmpty(unrendered, "Every shortcode should render as its emoji: " + string.Join(' ', unrendered));
        }
    }

    #endregion Public Methods
}
