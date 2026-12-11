namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="DocumentKinds"/> picks the mode a file opens in and the mode the
/// status bar's switch moves a tab to (PRD PLAIN-1, PLAIN-2, PLAIN-6).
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

    #endregion Public Methods
}
