namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Collections.Immutable;
using System.Linq;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying what <see cref="StatusBarViewModel"/> shows for the selected tab: the page's
/// reports of the cursor and the word counts, the tab's encoding and line ending, and a data file's syntax problems.
/// </summary>
[TestClass]
public sealed class StatusBarViewModelTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that the selected tab's report shows its line, column and word count.
    /// </summary>
    [TestMethod]
    public void Show_SelectedTab_ShowsCursorAndWords()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel tab = strip.Add(Snapshot(TabMode.LivePreview, Utf8(LineEnding.LineFeed)));
        strip.SelectedTab = tab;
        StatusBarViewModel status = new StatusBarViewModel(strip, static (_, _) => null);

        // Act (When)
        status.Show(Report(tab.Id, words: 245, selected: null));

        // Assert (Then)
        Assert.AreEqual("Ln 3, Col 7", status.Position, "The cursor's line and column should show.");
        Assert.AreEqual("245 words", status.Words, "The document's word count should show.");
    }

    /// <summary>
    /// Unit test to verify that a selection shows its word count out of the document's, with one word singular.
    /// </summary>
    /// <param name="words">The words in the document.</param>
    /// <param name="selected">The words selected.</param>
    /// <param name="expected">The text expected.</param>
    [TestMethod]
    [DataRow(245, 12, "12 of 245 words")]
    [DataRow(1, 1, "1 of 1 word")]
    [DataRow(245, 0, "0 of 245 words")]
    public void Show_Selection_ShowsSelectedOfTotal(int words, int selected, string expected)
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel tab = strip.Add(Snapshot(TabMode.LivePreview, Utf8(LineEnding.LineFeed)));
        strip.SelectedTab = tab;
        StatusBarViewModel status = new StatusBarViewModel(strip, static (_, _) => null);

        // Act (When)
        status.Show(Report(tab.Id, words, selected));

        // Assert (Then)
        Assert.AreEqual(expected, status.Words, "The selection's words should show out of the document's.");
    }

    /// <summary>
    /// Unit test to verify that a report for a tab that is not selected changes nothing.
    /// </summary>
    [TestMethod]
    public void Show_OtherTab_ShowsNothing()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel other = strip.Add(Snapshot(TabMode.LivePreview, Utf8(LineEnding.LineFeed)));
        strip.SelectedTab = strip.Add(Snapshot(TabMode.LivePreview, Utf8(LineEnding.LineFeed)));
        StatusBarViewModel status = new StatusBarViewModel(strip, static (_, _) => null);

        // Act (When)
        status.Show(Report(other.Id, words: 245, selected: null));

        // Assert (Then)
        Assert.AreEqual(string.Empty, status.Words, "Another tab's words should not show.");
    }

    /// <summary>
    /// Unit test to verify that Read mode shows the document's word count, without a line and column or the words
    /// in the hidden editor's selection.
    /// </summary>
    [TestMethod]
    public void Show_ReadMode_ShowsTotalOnly()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel tab = strip.Add(Snapshot(TabMode.Read, Utf8(LineEnding.LineFeed)));
        strip.SelectedTab = tab;
        StatusBarViewModel status = new StatusBarViewModel(strip, static (_, _) => null);

        // Act (When)
        status.Show(Report(tab.Id, words: 245, selected: 12));

        // Assert (Then)
        Assert.AreEqual(string.Empty, status.Position, "Read mode has no cursor to show.");
        Assert.AreEqual("245 words", status.Words, "Read mode should still show the word count.");
    }

    /// <summary>
    /// Unit test to verify that selecting a tab shows its encoding and line ending, and clears the last tab's counts
    /// until the page reports the new one's.
    /// </summary>
    [TestMethod]
    public void SelectedTab_Changed_ShowsItsFormatAndClearsCounts()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel first = strip.Add(Snapshot(TabMode.LivePreview, Utf8(LineEnding.LineFeed)));
        TextFormat utf16 = new TextFormat
        {
            Encoding = CodePage.Utf16LittleEndian,
            ByteOrderMark = true,
            LineEndings = Endings(LineEnding.CarriageReturnLineFeed),
        };
        TabViewModel second = strip.Add(Snapshot(TabMode.Source, utf16));
        strip.SelectedTab = first;
        StatusBarViewModel status = new StatusBarViewModel(strip, static (_, _) => null);
        status.Show(Report(first.Id, words: 245, selected: null));

        // Act (When)
        strip.SelectedTab = second;

        // Assert (Then)
        Assert.AreEqual("UTF-16 LE", status.EncodingName, "The new tab's encoding should show.");
        Assert.AreEqual("CRLF", status.LineEndingName, "The new tab's line ending should show.");
        Assert.AreEqual(string.Empty, status.Words, "The last tab's words should not show for the new one.");
    }

    /// <summary>
    /// Unit test to verify how encodings are named.
    /// </summary>
    /// <param name="codePage">The code page.</param>
    /// <param name="byteOrderMark">Whether the file has a byte-order mark.</param>
    /// <param name="expected">The name expected.</param>
    [TestMethod]
    [DataRow(65001, false, "UTF-8")]
    [DataRow(65001, true, "UTF-8 with BOM")]
    [DataRow(1201, true, "UTF-16 BE")]
    [DataRow(1252, false, "Western European (Windows)")]
    public void EncodingName_CodePage_NamesIt(int codePage, bool byteOrderMark, string expected)
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TextFormat format = new TextFormat
        {
            Encoding = new CodePage(codePage),
            ByteOrderMark = byteOrderMark,
            LineEndings = Endings(LineEnding.LineFeed),
        };

        // Act (When)
        strip.SelectedTab = strip.Add(Snapshot(TabMode.Source, format));
        StatusBarViewModel status = new StatusBarViewModel(strip, static (_, _) => null);

        // Assert (Then)
        Assert.AreEqual(expected, status.EncodingName, "The encoding should be named as editors name it.");
    }

    /// <summary>
    /// Unit test to verify that a text with no line break yet shows the ending its first new line gets.
    /// </summary>
    [TestMethod]
    public void LineEndingName_NoBreaks_ShowsCrlf()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TextFormat format = new TextFormat
        {
            Encoding = CodePage.Utf8,
            ByteOrderMark = false,
            LineEndings = LineEndings.None,
        };

        // Act (When)
        strip.SelectedTab = strip.Add(Snapshot(TabMode.LivePreview, format));
        StatusBarViewModel status = new StatusBarViewModel(strip, static (_, _) => null);

        // Assert (Then)
        Assert.AreEqual("CRLF", status.LineEndingName, "A new line in an empty document gets CRLF.");
    }

    /// <summary>
    /// Unit test to verify that the selected YAML tab's problems are counted, with one problem singular and none
    /// showing nothing.
    /// </summary>
    /// <param name="count">How many problems were found.</param>
    /// <param name="expected">The text expected.</param>
    [TestMethod]
    [DataRow(0, "")]
    [DataRow(1, "1 problem")]
    [DataRow(3, "3 problems")]
    public void ShowProblems_SelectedDataTab_CountsThem(int count, string expected)
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel tab = strip.Add(Snapshot(TabMode.Yaml, Utf8(LineEnding.LineFeed)));
        strip.SelectedTab = tab;
        StatusBarViewModel status = new StatusBarViewModel(strip, static (_, _) => null);

        // Act (When)
        status.ShowProblems(tab.Id, Problems(count));

        // Assert (Then)
        Assert.AreEqual(expected, status.Problems, "The selected tab's problems should be counted.");
    }

    /// <summary>
    /// Unit test to verify that problems found in a tab that is not selected change nothing.
    /// </summary>
    [TestMethod]
    public void ShowProblems_OtherTab_ShowsNothing()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabViewModel other = strip.Add(Snapshot(TabMode.Yaml, Utf8(LineEnding.LineFeed)));
        strip.SelectedTab = strip.Add(Snapshot(TabMode.Toml, Utf8(LineEnding.LineFeed)));
        StatusBarViewModel status = new StatusBarViewModel(strip, static (_, _) => null);

        // Act (When)
        status.ShowProblems(other.Id, Problems(2));

        // Assert (Then)
        Assert.AreEqual(string.Empty, status.Problems, "Another tab's problems should not show.");
    }

    /// <summary>
    /// Unit test to verify that switching the tab to plain text, whose problems nothing checks, clears the count.
    /// </summary>
    [TestMethod]
    public void Update_SwitchedToPlainText_ClearsProblems()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabSnapshot yaml = Snapshot(TabMode.Yaml, Utf8(LineEnding.LineFeed));
        TabViewModel tab = strip.Add(yaml);
        strip.SelectedTab = tab;
        StatusBarViewModel status = new StatusBarViewModel(strip, static (_, _) => null);
        status.ShowProblems(tab.Id, Problems(2));

        // Act (When)
        strip.Update(new TabSnapshot
        {
            Id = yaml.Id,
            Path = yaml.Path,
            Version = yaml.Version,
            Format = yaml.Format,
            Mode = TabMode.PlainText,
            Cursor = yaml.Cursor,
            ScrollTop = yaml.ScrollTop,
            Modified = false,
            ReadOnly = false,
            Disk = DiskState.Current,
        });

        // Assert (Then)
        Assert.AreEqual(string.Empty, status.Problems, "Plain text should show no problem count.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Creates the page's report of a cursor on line 3, column 7.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="words">The words in the document.</param>
    /// <param name="selected">The words selected, or <see langword="null"/> for none.</param>
    /// <returns>The report.</returns>
    private static StatusReported Report(TabId tab, int words, int? selected)
    {
        return new StatusReported
        {
            Tab = tab,
            Cursor = new CursorPlace(3, 7),
            Words = new WordCount(words),
            SelectedWords = selected is { } count ? new WordCount(count) : null,
        };
    }

    /// <summary>
    /// Creates the line endings of a text with two lines that end the same way.
    /// </summary>
    /// <param name="ending">The ending.</param>
    /// <returns>The line endings.</returns>
    private static LineEndings Endings(LineEnding ending)
    {
        return new LineEndings([new LineEndingRun { Ending = ending, Count = new LineCount(2) }]);
    }

    /// <summary>
    /// Creates the format of a UTF-8 file without a byte-order mark.
    /// </summary>
    /// <param name="ending">Its line ending.</param>
    /// <returns>The format.</returns>
    private static TextFormat Utf8(LineEnding ending)
    {
        return new TextFormat { Encoding = CodePage.Utf8, ByteOrderMark = false, LineEndings = Endings(ending) };
    }

    /// <summary>
    /// Makes a number of syntax problems.
    /// </summary>
    /// <param name="count">How many.</param>
    /// <returns>The problems.</returns>
    private static ImmutableArray<SyntaxProblem> Problems(int count)
    {
        SyntaxProblem problem = new SyntaxProblem
        {
            Range = new SourceRange(new SourceOffset(0), new SourceOffset(4)),
            Message = new ProblemMessage("did not find expected key"),
        };
        return [.. Enumerable.Repeat(problem, count)];
    }

    /// <summary>
    /// Creates a new tab with a file.
    /// </summary>
    /// <param name="mode">The tab's mode.</param>
    /// <param name="format">The format a save writes.</param>
    /// <returns>The tab's snapshot.</returns>
    private static TabSnapshot Snapshot(TabMode mode, TextFormat format)
    {
        return new TabSnapshot
        {
            Id = new TabId(Guid.NewGuid()),
            Path = new DocumentPath(@"C:\garden\plan.md"),
            Version = new TextVersion(1),
            Format = format,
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
