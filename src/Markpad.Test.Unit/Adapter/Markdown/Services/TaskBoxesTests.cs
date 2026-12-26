namespace Markpad.Test.Unit.Adapter.Markdown.Services;

using System;
using System.Globalization;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Text.RegularExpressions;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying which checkboxes <see cref="TaskBoxes"/> lets the page tick, through a whole
/// render.
/// </summary>
[TestClass]
public sealed class TaskBoxesTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that each of the document's tasks is enabled and says where its box is, in a nested list, a
    /// quote and a callout too.
    /// </summary>
    [TestMethod]
    public void Render_TasksEnabled_MarksEachTaskWithItsOffset()
    {
        // Arrange (Given)
        const string Text = "Plan\n\n- [ ] Sow\n  1. [x] Dig\n\n> - [ ] Water\n\n> [!tip]\n> - [X] Weed\n";
        int[] expected = Regex.Matches(Text, @"\[[ xX]\]").Select(static box => box.Index).ToArray();

        // Act (When)
        string html = Render(Text, enablesTasks: true);

        // Assert (Then)
        CollectionAssert.AreEqual(
            expected,
            EnabledOffsets(html),
            "Each task should be enabled with the offset of its box.");
        Assert.IsFalse(
            html.Contains("disabled", StringComparison.Ordinal),
            "No task of the document should stay disabled.");
    }

    /// <summary>
    /// Unit test to verify that a checkbox in raw HTML and one in front matter stay read-only, even when the raw HTML
    /// claims to be a task.
    /// </summary>
    [TestMethod]
    public void Render_TasksEnabled_LeavesOtherCheckboxesDisabled()
    {
        // Arrange (Given)
        const string Text = "---\ndone: true\n---\n\n- [ ] Sow\n\n<input type=\"checkbox\" data-task-from=\"22\">\n";

        // Act (When)
        string html = Render(Text, enablesTasks: true);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { Text.IndexOf("[ ]", StringComparison.Ordinal) },
            EnabledOffsets(html),
            "Only the document's own task should be enabled.");
        Assert.HasCount(
            2,
            Regex.Matches(html, "<input[^>]*disabled"),
            "The front matter's checkbox and the raw HTML's should stay disabled.");
        Assert.HasCount(
            1,
            Regex.Matches(html, TaskBoxes.AttributeName),
            "The raw HTML's claim to be a task should be removed.");
    }

    /// <summary>
    /// Unit test to verify that a task in an embedded note, whose text is in another file, stays read-only.
    /// </summary>
    [TestMethod]
    public void Render_TasksEnabled_LeavesAnEmbeddedNotesTasksDisabled()
    {
        // Arrange (Given)
        const string Text = "- [ ] Sow\n\n![[chores]]\n";

        // Act (When)
        string html = Render(Text, enablesTasks: true);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { 2 },
            EnabledOffsets(html),
            "Only the shown note's task should be enabled.");
        Assert.HasCount(
            1,
            Regex.Matches(html, "<input[^>]*disabled"),
            "The embedded note's task should be shown, disabled.");
    }

    /// <summary>
    /// Unit test to verify that a render that does not ask for tasks, as an export or a print, has them read-only.
    /// </summary>
    [TestMethod]
    public void Render_TasksNotEnabled_LeavesTheHtmlAsItWas()
    {
        // Arrange (Given)
        const string Text = "- [ ] Sow\n";

        // Act (When)
        string html = Render(Text, enablesTasks: false);

        // Assert (Then)
        StringAssert.Contains(
            html,
            "<input disabled=\"\" type=\"checkbox\"> Sow",
            "The task should be a read-only checkbox that carries no offset.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Renders a note beside an invented one named <c>chores</c>, which holds a task.
    /// </summary>
    /// <param name="text">The note's text.</param>
    /// <param name="enablesTasks">Whether its tasks can be ticked.</param>
    /// <returns>The rendered HTML.</returns>
    private static string Render(string text, bool enablesTasks)
    {
        MockFileSystem files = MarkdownAdapterTestHost.CreateGarden();
        files.AddFile(@"C:\garden\notes\chores.md", new MockFileData("- [ ] Sharpen the spade\n"));
        RenderOptions options = MarkdownAdapterTestHost.Options with { EnablesTasks = enablesTasks };
        using (ServiceProvider provider = MarkdownAdapterTestHost.CreateProvider(files))
        {
            IMarkdownRenderer renderer = provider.GetRequiredService<IMarkdownRenderer>();
            return renderer.Render(new MarkdownSource(text), MarkdownAdapterTestHost.Location, options).Body.Value;
        }
    }

    /// <summary>
    /// Reads the offsets of the enabled task boxes.
    /// </summary>
    /// <param name="html">The rendered HTML.</param>
    /// <returns>The offsets, in order.</returns>
    private static int[] EnabledOffsets(string html)
    {
        return Regex.Matches(html, "<input(?![^>]*disabled)[^>]*" + TaskBoxes.AttributeName + "=\"([0-9]+)\"")
            .Select(static box => int.Parse(box.Groups[1].Value, CultureInfo.InvariantCulture))
            .ToArray();
    }

    #endregion Private Methods
}
