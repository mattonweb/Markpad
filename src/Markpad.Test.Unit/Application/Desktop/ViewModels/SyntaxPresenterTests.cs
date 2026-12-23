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
        StatusBarViewModel status = StatusBar(strip);
        Task<string> counted = Counted(status);
        _ = new SyntaxPresenter(strip, page, checker, status);
        TabViewModel tab = strip.Add(Snapshot(mode));

        // Act (When)
        strip.SelectedTab = tab;
        string count = await counted.WaitAsync(Patience).ConfigureAwait(false);

        // Assert (Then)
        Assert.AreEqual("1 problem", count, "The status bar should count the problems found.");
        CollectionAssert.AreEqual(
            new[] { Misindented },
            page.Problems[0].Problems,
            "The page should get the problems found.");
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
        SyntaxPresenter presenter = new SyntaxPresenter(strip, page, checker, StatusBar(strip));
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

    /// <summary>
    /// Unit test to verify that the status bar's count, once clicked, has the page list the selected tab's problems.
    /// </summary>
    /// <returns>A task that completes when the check is done.</returns>
    [TestMethod]
    public async Task ListProblems_TabWithProblems_TogglesThePagesList()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        RecordingPage page = new RecordingPage();
        StatusBarViewModel status = StatusBar(strip);
        Task<string> counted = Counted(status);
        _ = new SyntaxPresenter(strip, page, new FakeSyntaxChecker([Misindented]), status);
        TabViewModel tab = strip.Add(Snapshot(TabMode.Yaml));
        strip.SelectedTab = tab;
        await counted.WaitAsync(Patience).ConfigureAwait(false);

        // Act (When)
        status.ListProblemsCommand.Execute(null);

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { tab.Id },
            page.ProblemLists,
            "The page should be asked once, for the selected tab.");
    }

    /// <summary>
    /// Unit test to verify that nothing is listed while the selected tab has no problems.
    /// </summary>
    [TestMethod]
    public void ListProblems_NoProblems_AsksNothing()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        RecordingPage page = new RecordingPage();
        StatusBarViewModel status = StatusBar(strip);
        _ = new SyntaxPresenter(strip, page, new FakeSyntaxChecker([]), status);
        strip.SelectedTab = strip.Add(Snapshot(TabMode.Yaml));

        // Act (When)
        status.ListProblemsCommand.Execute(null);

        // Assert (Then)
        Assert.IsEmpty(page.ProblemLists, "The page should not be asked for an empty list.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Creates a status bar over a tab strip.
    /// </summary>
    /// <param name="strip">The tab strip.</param>
    /// <returns>The status bar.</returns>
    private static StatusBarViewModel StatusBar(TabStripViewModel strip)
    {
        return new StatusBarViewModel(strip, static (_, _) => null);
    }

    /// <summary>
    /// Waits for the status bar to count problems.
    /// </summary>
    /// <param name="status">The status bar.</param>
    /// <returns>The first count it shows.</returns>
    private static Task<string> Counted(StatusBarViewModel status)
    {
        TaskCompletionSource<string> counted = new TaskCompletionSource<string>();
        status.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(StatusBarViewModel.Problems) && status.Problems.Length > 0)
            {
                counted.TrySetResult(status.Problems);
            }
        };
        return counted.Task;
    }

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
