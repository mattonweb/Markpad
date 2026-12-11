namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="DocumentKinds"/> picks the mode a file opens in and the mode the
/// status bar's switch moves a tab to (PRD PLAIN-1, PLAIN-2, PLAIN-6), and the mode a tab shows in after Save As.
/// </summary>
[TestClass]
public sealed class DocumentKindsTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that Markdown opens in the settings' mode, YAML and TOML in their own, in any case, and any
    /// other file as plain text.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="expected">The mode it opens in.</param>
    [TestMethod]
    [DataRow(@"C:\garden\plan.md", TabMode.Source)]
    [DataRow(@"C:\garden\beds.yml", TabMode.Yaml)]
    [DataRow(@"C:\garden\BEDS.YAML", TabMode.Yaml)]
    [DataRow(@"C:\garden\greenhouse.toml", TabMode.Toml)]
    [DataRow(@"C:\garden\notes.txt", TabMode.PlainText)]
    [DataRow(@"C:\garden\seeds.json", TabMode.PlainText)]
    [DataRow(@"C:\garden\README", TabMode.PlainText)]
    public void OpenModeOf_Path_PicksTheFilesMode(string path, TabMode expected)
    {
        // Arrange (Given)
        TabMode markdownMode = TabMode.Source;

        // Act (When)
        TabMode mode = DocumentKinds.OpenModeOf(path, markdownMode);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            mode,
            $"'{path}' should open in {expected}.");
    }

    /// <summary>
    /// Unit test to verify that the switch moves any tab that is not plain text to plain text, and a plain-text tab
    /// to its file's own kind: YAML or TOML for a data file, Markdown for any other file and for an untitled tab.
    /// </summary>
    /// <param name="mode">The tab's mode.</param>
    /// <param name="path">The tab's file, or <see langword="null"/> while it is untitled.</param>
    /// <param name="expected">The mode the switch moves it to.</param>
    [TestMethod]
    [DataRow(TabMode.Yaml, @"C:\garden\beds.yaml", TabMode.PlainText)]
    [DataRow(TabMode.Read, @"C:\garden\plan.md", TabMode.PlainText)]
    [DataRow(TabMode.PlainText, @"C:\garden\beds.yml", TabMode.Yaml)]
    [DataRow(TabMode.PlainText, @"C:\garden\greenhouse.toml", TabMode.Toml)]
    [DataRow(TabMode.PlainText, @"C:\garden\notes.txt", TabMode.LivePreview)]
    [DataRow(TabMode.PlainText, null, TabMode.LivePreview)]
    public void SwitchedFrom_Mode_MovesBetweenItsKindAndPlainText(TabMode mode, string? path, TabMode expected)
    {
        // Arrange (Given)
        TabMode markdownMode = TabMode.LivePreview;

        // Act (When)
        TabMode switched = DocumentKinds.SwitchedFrom(mode, path, markdownMode);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            switched,
            $"A {mode} tab of '{path}' should switch to {expected}.");
    }

    /// <summary>
    /// Unit test to verify that only the three Markdown modes count as Markdown.
    /// </summary>
    /// <param name="mode">The mode.</param>
    /// <param name="expected">Whether it shows Markdown.</param>
    [TestMethod]
    [DataRow(TabMode.LivePreview, true)]
    [DataRow(TabMode.Source, true)]
    [DataRow(TabMode.Read, true)]
    [DataRow(TabMode.PlainText, false)]
    [DataRow(TabMode.Yaml, false)]
    [DataRow(TabMode.Toml, false)]
    public void IsMarkdown_Mode_TellsMarkdown(TabMode mode, bool expected)
    {
        // Arrange (Given)
        TabMode shown = mode;

        // Act (When)
        bool markdown = DocumentKinds.IsMarkdown(shown);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            markdown,
            $"{shown} should {(expected ? string.Empty : "not ")}count as Markdown.");
    }

    /// <summary>
    /// Unit test to verify that Save As keeps the tab's mode while the file's kind stays the same, and otherwise
    /// shows the tab as the new file opens; a Markdown tab saved as Markdown keeps its Markdown mode.
    /// </summary>
    /// <param name="mode">The tab's mode before Save As.</param>
    /// <param name="oldPath">The tab's file before, or <see langword="null"/> while it was untitled.</param>
    /// <param name="newPath">The file Save As wrote.</param>
    /// <param name="expected">The mode the tab shows in after.</param>
    [TestMethod]
    [DataRow(TabMode.Source, @"C:\garden\plan.md", @"C:\garden\beds.yaml", TabMode.Yaml)]
    [DataRow(TabMode.LivePreview, null, @"C:\garden\greenhouse.toml", TabMode.Toml)]
    [DataRow(TabMode.PlainText, @"C:\garden\notes.txt", @"C:\garden\beds.yml", TabMode.Yaml)]
    [DataRow(TabMode.Yaml, @"C:\garden\beds.yaml", @"C:\garden\plan.md", TabMode.LivePreview)]
    [DataRow(TabMode.Toml, @"C:\garden\greenhouse.toml", @"C:\garden\notes.txt", TabMode.PlainText)]
    [DataRow(TabMode.Read, @"C:\garden\plan.md", @"C:\garden\plan copy.md", TabMode.Read)]
    [DataRow(TabMode.Source, null, @"C:\garden\plan.md", TabMode.Source)]
    [DataRow(TabMode.PlainText, @"C:\garden\beds.yaml", @"C:\garden\beds copy.yml", TabMode.PlainText)]
    [DataRow(TabMode.LivePreview, @"C:\garden\notes.txt", @"C:\garden\notes copy.txt", TabMode.LivePreview)]
    [DataRow(TabMode.LivePreview, null, @"C:\garden\notes.txt", TabMode.PlainText)]
    public void SavedAsModeOf_NewFile_ShowsTheTabAsItsKind(
        TabMode mode,
        string? oldPath,
        string newPath,
        TabMode expected)
    {
        // Arrange (Given)
        TabMode markdownMode = TabMode.LivePreview;

        // Act (When)
        TabMode saved = DocumentKinds.SavedAsModeOf(mode, oldPath, newPath, markdownMode);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            saved,
            $"A {mode} tab of '{oldPath}' saved as '{newPath}' should show as {expected}.");
    }

    /// <summary>
    /// Unit test to verify that the <c>openMode</c> setting names the mode Markdown opens in.
    /// </summary>
    /// <param name="setting">The setting.</param>
    /// <param name="expected">The mode.</param>
    [TestMethod]
    [DataRow(OpenMode.LivePreview, TabMode.LivePreview)]
    [DataRow(OpenMode.Source, TabMode.Source)]
    [DataRow(OpenMode.Read, TabMode.Read)]
    public void MarkdownModeOf_Setting_NamesTheMode(OpenMode setting, TabMode expected)
    {
        // Arrange (Given)
        OpenMode chosen = setting;

        // Act (When)
        TabMode mode = DocumentKinds.MarkdownModeOf(chosen);

        // Assert (Then)
        Assert.AreEqual(
            expected,
            mode,
            $"The {chosen} setting should open Markdown in {expected}.");
    }

    #endregion Public Methods
}
