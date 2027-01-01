namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System.IO.Abstractions.TestingHelpers;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying which files <see cref="NoteEmbeds"/> shows as notes, through a whole render.
/// </summary>
[TestClass]
public sealed class NoteEmbedsTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that an embed of a file with any Markdown extension shows the note's text in place, where
    /// any other file would be a link.
    /// </summary>
    /// <param name="name">The embedded file.</param>
    [TestMethod]
    [DataRow("chores.md")]
    [DataRow("chores.markdown")]
    [DataRow("chores.mdown")]
    [DataRow("chores.mkd")]
    public void Render_EmbedOfAMarkdownFile_ShowsItsText(string name)
    {
        // Arrange (Given)
        MockFileSystem files = MarkdownAdapterTestHost.CreateGarden();
        files.AddFile(@"C:\garden\notes\" + name, new MockFileData("Sharpen the spade\n"));
        MarkdownSource source = new MarkdownSource("![[" + name + "]]\n");
        string html;

        // Act (When)
        using (ServiceProvider provider = MarkdownAdapterTestHost.CreateProvider(files))
        {
            IMarkdownRenderer renderer = provider.GetRequiredService<IMarkdownRenderer>();
            html = renderer.Render(source, MarkdownAdapterTestHost.Location, MarkdownAdapterTestHost.Options).Body.Value;
        }

        // Assert (Then)
        StringAssert.Contains(html, "Sharpen the spade", "The note's text should be shown in the embed.");
    }

    #endregion Public Methods
}
