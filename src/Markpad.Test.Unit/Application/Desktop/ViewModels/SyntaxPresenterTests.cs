namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Collections.Immutable;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying that <see cref="SyntaxPresenter"/> checks the selected YAML or TOML tab and
/// hands its problems to the page and the status bar, and leaves every other tab alone (PRD PLAIN-7).
/// </summary>
[TestClass]
public sealed class SyntaxPresenterTests
{
    /// <summary>
    /// How long a test waits for a check that runs off the test's thread.
    /// </summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The problem the fake checker finds.
    /// </summary>
    private static readonly SyntaxProblem Misindented = new SyntaxProblem
    {
        Range = new SourceRange(new SourceOffset(104), new SourceOffset(114)),
        Message = new ProblemMessage("did not find expected key"),
    };

    #region Public Methods

    /// <summary>
    /// Unit test to verify that selecting a data tab checks it in its own format at once, and that the page and the
    /// status bar both get its problems, the page with the version they were found in.
    /// </summary>
    /// <param name="mode">The tab's mode.</param>
    /// <param name="expected">The format it is checked as.</param>
    /// <returns>A task that completes when the check is done.</returns>
    [TestMethod]
    [DataRow(TabMode.Yaml, DataFormat.Yaml)]
    [DataRow(TabMode.Toml, DataFormat.Toml)]
    public async Task Follow_DataTabSelected_HandsItsProblemsOn(TabMode mode, DataFormat expected)
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        RecordingPage page = new RecordingPage();
        FakeSyntaxChecker checker = new FakeSyntaxChecker([Misindented]);
        TaskCompletionSource<ImmutableArray<SyntaxProblem>> found =
            new TaskCompletionSource<ImmutableArray<SyntaxProblem>>();
        _ = new SyntaxPresenter(strip, page, checker, (_, problems) => found.TrySetResult(problems));
        TabViewModel tab = strip.Add(Snapshot(mode));

        // Act (When)
        strip.SelectedTab = tab;
        ImmutableArray<SyntaxProblem> problems = await found.Task.WaitAsync(Patience).ConfigureAwait(false);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { Misindented },
            problems,
            "The status bar should get the problems found.");
        Assert.AreEqual(
            (tab.Id, new TextVersion(3)),
            (page.Problems[0].Tab, page.Problems[0].Version),
            "The page should get the problems with the tab and the version they were found in.");
        CollectionAssert.AreEqual(
            new[] { expected },
            checker.Formats,
            "The tab should be checked once, in its own format.");
    }

    /// <summary>
    /// Unit test to verify that a tab that is not YAML or TOML is never checked and the page is sent nothing.
    /// </summary>
    /// <param name="mode">The tab's mode.</param>
    /// <returns>A task that completes when the check is done.</returns>
    [TestMethod]
    [DataRow(TabMode.PlainText)]
    [DataRow(TabMode.LivePreview)]
    [DataRow(TabMode.Source)]
    public async Task CheckAsync_OtherTab_ChecksNothing(TabMode mode)
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        RecordingPage page = new RecordingPage();
        FakeSyntaxChecker checker = new FakeSyntaxChecker([Misindented]);
        SyntaxPresenter presenter = new SyntaxPresenter(strip, page, checker, (_, _) => { });
        strip.SelectedTab = strip.Add(Snapshot(mode));

        // Act (When)
        await presenter.CheckAsync().ConfigureAwait(false);

        // Assert (Then)
        Assert.IsEmpty(
            checker.Formats,
            "A tab that is not YAML or TOML should not be checked.");
        Assert.IsEmpty(
            page.Problems,
            "The page should be sent no problems.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Creates a tab with a file and its text.
    /// </summary>
    /// <param name="mode">The tab's mode.</param>
    /// <returns>The tab's snapshot.</returns>
    private static TabSnapshot Snapshot(TabMode mode)
    {
        return new TabSnapshot
        {
            Id = new TabId(Guid.NewGuid()),
            Path = new DocumentPath(@"C:\garden\seed-order.yml"),
            Text = new SessionText("items:\n  - seed: Broad bean\n  packets: 1\n"),
            Version = new TextVersion(3),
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
