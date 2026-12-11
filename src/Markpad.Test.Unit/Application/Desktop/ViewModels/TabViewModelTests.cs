namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="TabViewModel"/> names a tab and the status bar's switch between
/// a file's own kind and plain text (PRD PLAIN-2, PLAIN-6).
/// </summary>
[TestClass]
public sealed class TabViewModelTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a Markdown file shown as Markdown is titled without its extension, and any other file
    /// with its whole name, whichever way it is shown.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="mode">How its tab shows it.</param>
    /// <param name="expected">The title.</param>
    [TestMethod]
    [DataRow(@"C:\garden\plan.md", TabMode.LivePreview, "plan")]
    [DataRow(@"C:\garden\plan.md", TabMode.PlainText, "plan.md")]
    [DataRow(@"C:\garden\notes.txt", TabMode.PlainText, "notes.txt")]
    [DataRow(@"C:\garden\notes.txt", TabMode.Read, "notes.txt")]
    [DataRow(@"C:\garden\beds.yaml", TabMode.Yaml, "beds.yaml")]
    public void Title_FileAndMode_NamesTheTab(string path, TabMode mode, string expected)
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();

        // Act (When)
        TabViewModel tab = strip.Add(Snapshot(new TabId(Guid.NewGuid()), path, mode));

        // Assert (Then)
        Assert.AreEqual(
            expected,
            tab.Title,
            "Only a Markdown file shown as Markdown should drop its extension.");
    }

    /// <summary>
    /// Unit test to verify that the switch names how a plain-text tab is shown and what clicking it does.
    /// </summary>
    [TestMethod]
    public void KindName_PlainTextTab_OffersMarkdown()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();

        // Act (When)
        TabViewModel tab = strip.Add(Snapshot(new TabId(Guid.NewGuid()), @"C:\garden\notes.txt", TabMode.PlainText));

        // Assert (Then)
        Assert.AreEqual(
            "Plain text",
            tab.KindName,
            "The switch should say the tab is shown as plain text.");
        Assert.AreEqual(
            "Show as Markdown",
            tab.KindTip,
            "The switch's tip should say clicking shows it as Markdown.");
    }

    /// <summary>
    /// Unit test to verify that the switch names a data file's tab by its kind, offers plain text, and offers the
    /// file's own kind back once it shows as plain text, never Markdown.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="mode">How its tab shows it.</param>
    /// <param name="expectedName">The switch's name.</param>
    /// <param name="expectedTip">The switch's tip.</param>
    [TestMethod]
    [DataRow(@"C:\garden\beds.yaml", TabMode.Yaml, "YAML", "Show as plain text")]
    [DataRow(@"C:\garden\beds.yml", TabMode.PlainText, "Plain text", "Show as YAML")]
    [DataRow(@"C:\garden\greenhouse.toml", TabMode.Toml, "TOML", "Show as plain text")]
    [DataRow(@"C:\garden\greenhouse.toml", TabMode.PlainText, "Plain text", "Show as TOML")]
    public void KindName_DataFileTab_OffersItsOwnKind(
        string path,
        TabMode mode,
        string expectedName,
        string expectedTip)
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();

        // Act (When)
        TabViewModel tab = strip.Add(Snapshot(new TabId(Guid.NewGuid()), path, mode));

        // Assert (Then)
        Assert.AreEqual(
            expectedName,
            tab.KindName,
            "The switch should name how the tab is shown.");
        Assert.AreEqual(
            expectedTip,
            tab.KindTip,
            "The switch's tip should offer plain text, or the file's own kind.");
        Assert.IsFalse(
            tab.IsMarkdown,
            "Reading and exporting as Markdown should not be offered for a data file.");
    }

    /// <summary>
    /// Unit test to verify that once the tab is switched to Markdown, the switch, the title and the commands that
    /// need Markdown follow.
    /// </summary>
    [TestMethod]
    public void Update_SwitchedToMarkdown_ChangesTheSwitch()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabId id = new TabId(Guid.NewGuid());
        TabViewModel tab = strip.Add(Snapshot(id, @"C:\garden\notes.txt", TabMode.PlainText));

        // Act (When)
        strip.Update(Snapshot(id, @"C:\garden\notes.txt", TabMode.LivePreview));

        // Assert (Then)
        Assert.AreEqual(
            "Markdown",
            tab.KindName,
            "The switch should say the tab is shown as Markdown.");
        Assert.AreEqual(
            "Show as plain text",
            tab.KindTip,
            "The switch's tip should say clicking shows it as plain text.");
        Assert.IsTrue(
            tab.IsMarkdown,
            "Reading, exporting and printing should be offered for the tab.");
    }

    /// <summary>
    /// Unit test to verify which extensions mark a Markdown file, in any case.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="expected">Whether it is Markdown.</param>
    [TestMethod]
    [DataRow(@"C:\garden\plan.md", true)]
    [DataRow(@"C:\garden\PLAN.MARKDOWN", true)]
    [DataRow(@"C:\garden\plan.mdown", true)]
    [DataRow(@"C:\garden\plan.mkd", true)]
    [DataRow(@"C:\garden\notes.txt", false)]
    [DataRow(@"C:\garden\README", false)]
    public void HasMarkdownExtension_Path_TellsMarkdown(string path, bool expected)
    {
        // Arrange (Given)
        string file = path;

        // Act (When)
        bool markdown = MarkdownFiles.HasMarkdownExtension(file);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            markdown,
            $"'{file}' should {(expected ? string.Empty : "not ")}be taken for Markdown.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes a tab's snapshot.
    /// </summary>
    /// <param name="id">The tab.</param>
    /// <param name="path">Its file.</param>
    /// <param name="mode">How it is shown.</param>
    /// <returns>The snapshot.</returns>
    private static TabSnapshot Snapshot(TabId id, string path, TabMode mode)
    {
        return new TabSnapshot
        {
            Id = id,
            Path = new DocumentPath(path),
            Version = new TextVersion(1),
            Mode = mode,
            Cursor = new TextPosition(0),
            ScrollTop = new TextPosition(0),
            Modified = false,
            ReadOnly = false,
            Disk = DiskState.Current,
        };
    }

    #endregion Private Methods
}
