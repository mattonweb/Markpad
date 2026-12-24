namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="StatusBarViewModel"/> and <see cref="TextFormats"/> change and
/// offer the encoding and line endings a tab's next save writes (PRD EDIT-10), and the encodings its file can be read
/// in again (PRD EDIT-16).
/// </summary>
[TestClass]
public sealed class StatusBarFormatTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that choosing another encoding asks the workspace for it, keeping each line's ending, and
    /// shows the result.
    /// </summary>
    [TestMethod]
    public void ChooseEncoding_OtherEncoding_ChangesItAndShowsIt()
    {
        // Arrange (Given)
        List<FormatChoice> choices = [];
        (TabStripViewModel strip, StatusBarViewModel status) = Bar(Format(LineEnding.LineFeed), choices);
        EncodingOption withMark = status.EncodingOptions().Single(option => option.Name == "UTF-8 with BOM");

        // Act (When)
        status.ChooseEncodingCommand.Execute(withMark);

        // Assert (Then)
        Assert.HasCount(1, choices, "The workspace should be asked once.");
        Assert.IsTrue(choices[0].ByteOrderMark, "The choice should have the byte-order mark.");
        Assert.IsNull(choices[0].LineEnding, "Each line's ending should stay as it is.");
        Assert.AreEqual("UTF-8 with BOM", status.EncodingName, "The bar should show the new encoding.");
        Assert.IsTrue(strip.SelectedTab!.Modified, "The tab should show it has a change to save.");
    }

    /// <summary>
    /// Unit test to verify that choosing the tab's own encoding asks nothing of the workspace.
    /// </summary>
    [TestMethod]
    public void ChooseEncoding_OwnEncoding_ChangesNothing()
    {
        // Arrange (Given)
        List<FormatChoice> choices = [];
        (_, StatusBarViewModel status) = Bar(Format(LineEnding.LineFeed), choices);
        EncodingOption own = status.EncodingOptions().Single(option => option.Matches(status.Format));

        // Act (When)
        status.ChooseEncodingCommand.Execute(own);

        // Assert (Then)
        Assert.IsEmpty(choices, "The tab's own encoding should change nothing.");
    }

    /// <summary>
    /// Unit test to verify that choosing LF asks for it on every line, keeping the encoding, and shows it.
    /// </summary>
    [TestMethod]
    public void ChooseLineEnding_LineFeed_ChangesEveryLineAndKeepsEncoding()
    {
        // Arrange (Given)
        List<FormatChoice> choices = [];
        (_, StatusBarViewModel status) = Bar(Format(LineEnding.CarriageReturnLineFeed), choices);

        // Act (When)
        status.ChooseLineEndingCommand.Execute(LineEnding.LineFeed);

        // Assert (Then)
        Assert.HasCount(1, choices, "The workspace should be asked once.");
        Assert.AreEqual(LineEnding.LineFeed, choices[0].LineEnding, "Every line should end with LF.");
        Assert.AreEqual(CodePage.Utf8, choices[0].Encoding, "The encoding should stay.");
        Assert.AreEqual("LF", status.LineEndingName, "The bar should show the new ending.");
    }

    /// <summary>
    /// Unit test to verify that a text with no line breaks shows the ending its first one takes.
    /// </summary>
    [TestMethod]
    public void LineEndingName_NoBreaksInLineFeedTab_ShowsLf()
    {
        // Arrange (Given)
        LineEndings none = new LineEndings([], LineEnding.LineFeed);

        // Act (When)
        (_, StatusBarViewModel status) = Bar(Format(CodePage.Utf8, none), []);

        // Assert (Then)
        Assert.AreEqual("LF", status.LineEndingName, "The bar should show the ending the first new line takes.");
    }

    /// <summary>
    /// Unit test to verify that lines that end in more than one way mark no ending as the tab's own, so either can be
    /// chosen, and a text with no line breaks marks the one its first takes.
    /// </summary>
    [TestMethod]
    public void UniformLineEnding_MixedOrNoBreaks_MarksOnlyTheSecond()
    {
        // Arrange (Given)
        LineEndings mixed = new LineEndings(
        [
            new LineEndingRun { Ending = LineEnding.CarriageReturnLineFeed, Count = new LineCount(3) },
            new LineEndingRun { Ending = LineEnding.LineFeed, Count = new LineCount(1) },
        ]);
        (_, StatusBarViewModel mixedBar) = Bar(Format(CodePage.Utf8, mixed), []);
        (_, StatusBarViewModel oneLine) = Bar(Format(CodePage.Utf8, LineEndings.None), []);

        // Act (When)
        LineEnding? marked = mixedBar.UniformLineEnding;
        LineEnding? next = oneLine.UniformLineEnding;

        // Assert (Then)
        Assert.IsNull(marked, "Mixed lines should mark no ending.");
        Assert.AreEqual(LineEnding.CarriageReturnLineFeed, next, "One line should mark the ending its first break takes.");
    }

    /// <summary>
    /// Unit test to verify that choosing LF in a text with no line breaks shows it, though the file would not change.
    /// </summary>
    [TestMethod]
    public void ChooseLineEnding_NoBreaks_ShowsIt()
    {
        // Arrange (Given)
        TabStripViewModel strip = new TabStripViewModel();
        TabSnapshot tab = Snapshot(Format(CodePage.Utf8, LineEndings.None));
        TabSnapshot changed = WithEndings(tab, new LineEndings([], LineEnding.LineFeed));
        strip.SelectedTab = strip.Add(tab);
        StatusBarViewModel status = new StatusBarViewModel(strip, (_, _) => changed);

        // Act (When)
        status.ChooseLineEndingCommand.Execute(LineEnding.LineFeed);

        // Assert (Then)
        Assert.AreEqual("LF", status.LineEndingName, "The bar should show the ending chosen.");
        Assert.AreEqual(LineEnding.LineFeed, status.UniformLineEnding, "The menu should mark it.");
    }

    /// <summary>
    /// Unit test to verify the encodings offered: UTF-8 both ways, UTF-16 both ways, the system's code page, and the
    /// tab's own when it is none of these.
    /// </summary>
    [TestMethod]
    public void EncodingOptions_OtherCodePage_OffersItLast()
    {
        // Arrange (Given)
        TextFormat cyrillic = Format(new CodePage(1251), Endings(LineEnding.LineFeed));

        // Act (When)
        ImmutableArray<EncodingOption> options = TextFormats.EncodingOptions(cyrillic, new CodePage(1252));

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[]
            {
                "UTF-8", "UTF-8 with BOM", "UTF-16 LE", "UTF-16 BE", "Western European (Windows)", "Cyrillic (Windows)",
            },
            options.Select(option => option.Name).ToArray(),
            "The options should be offered in this order.");
    }

    /// <summary>
    /// Unit test to verify that a system whose code page is UTF-8 offers it once.
    /// </summary>
    [TestMethod]
    public void EncodingOptions_SystemUtf8_OffersItOnce()
    {
        // Arrange (Given)
        TextFormat utf8 = Format(LineEnding.LineFeed);

        // Act (When)
        ImmutableArray<EncodingOption> options = TextFormats.EncodingOptions(utf8, CodePage.Utf8);

        // Assert (Then)
        Assert.HasCount(4, options, "UTF-8 should not be offered twice.");
    }

    /// <summary>
    /// Unit test to verify that UTF-16 without a byte-order mark, which is rare, says so.
    /// </summary>
    [TestMethod]
    public void EncodingName_Utf16WithoutMark_SaysSo()
    {
        // Act (When)
        string name = TextFormats.EncodingName(CodePage.Utf16LittleEndian, byteOrderMark: false);

        // Assert (Then)
        Assert.AreEqual("UTF-16 LE without BOM", name, "The missing mark should be named.");
    }

    /// <summary>
    /// Unit test to verify the encodings a file can be reopened in: Unicode first, then the older ones by name, each
    /// with a name of its own, and the file's own among them.
    /// </summary>
    [TestMethod]
    public void ReopenOptions_OtherCodePage_ListsEachOnce()
    {
        // Act (When)
        ImmutableArray<EncodingOption> options =
            TextFormats.ReopenOptions(new CodePage(28592), new CodePage(1252));
        string[] names = options.Select(option => option.Name).ToArray();

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "UTF-8", "UTF-16 LE", "UTF-16 BE" },
            names.Take(3).ToArray(),
            "Unicode should come first.");
        CollectionAssert.AreEqual(
            names.Skip(3).Order(StringComparer.CurrentCulture).ToArray(),
            names.Skip(3).ToArray(),
            "The older encodings should be in order of name.");
        CollectionAssert.AllItemsAreUnique(names, "Each encoding should have a name of its own.");
        CollectionAssert.Contains(names, "Cyrillic (Windows)", "Windows' other code pages should be offered.");
        Assert.HasCount(1, options.Where(option => option.Encoding.Value == 28592), "The file's own should be too.");
    }

    /// <summary>
    /// Unit test to verify that choosing an encoding to reopen with asks the window for it, only for a tab with a file.
    /// </summary>
    /// <param name="hasFile">Whether the tab has a file.</param>
    /// <param name="requests">How many times the window should be asked.</param>
    [TestMethod]
    [DataRow(true, 1)]
    [DataRow(false, 0)]
    public void Reopen_Option_AsksWindowWhenThereIsAFile(bool hasFile, int requests)
    {
        // Arrange (Given)
        (TabStripViewModel strip, StatusBarViewModel status) = Bar(Format(LineEnding.LineFeed), []);
        strip.Update(WithFile(strip.SelectedTab!.Snapshot, hasFile ? CodePage.Utf8 : null));
        List<EncodingOption> asked = [];
        status.ReopenRequested += (_, option) => asked.Add(option);

        // Act (When)
        status.ReopenCommand.Execute(status.ReopenOptions()[0]);

        // Assert (Then)
        Assert.HasCount(requests, asked, "Only a tab with a file can be reopened.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gives a tab the encoding its file was read in.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="encoding">The encoding, or <see langword="null"/> for a tab with no file.</param>
    /// <returns>The tab's snapshot.</returns>
    private static TabSnapshot WithFile(TabSnapshot tab, CodePage? encoding)
    {
        return tab with { FileEncoding = encoding };
    }

    /// <summary>
    /// Gives a tab other line endings, in UTF-8.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="endings">The line endings.</param>
    /// <returns>The tab's snapshot.</returns>
    private static TabSnapshot WithEndings(TabSnapshot tab, LineEndings endings)
    {
        return tab with { Format = Format(CodePage.Utf8, endings) };
    }

    /// <summary>
    /// Makes a status bar over one selected tab whose format changes as the workspace would change it.
    /// </summary>
    /// <param name="format">The tab's format.</param>
    /// <param name="choices">Receives every choice the workspace is asked for.</param>
    /// <returns>The tab strip and the status bar.</returns>
    private static (TabStripViewModel Strip, StatusBarViewModel Status) Bar(
        TextFormat format,
        List<FormatChoice> choices)
    {
        TabStripViewModel strip = new TabStripViewModel();
        TabSnapshot tab = Snapshot(format);
        strip.SelectedTab = strip.Add(tab);
        StatusBarViewModel status = new StatusBarViewModel(strip, (id, choice) =>
        {
            choices.Add(choice);
            TextFormat changed = format with
            {
                Encoding = choice.Encoding,
                ByteOrderMark = choice.ByteOrderMark,
                LineEndings = choice.LineEnding is LineEnding ending ? Endings(ending) : format.LineEndings,
            };
            return tab with { Format = changed, Modified = true };
        });
        return (strip, status);
    }

    /// <summary>
    /// Makes the format of a UTF-8 file without a byte-order mark, whose two lines end the same way.
    /// </summary>
    /// <param name="ending">How its lines end.</param>
    /// <returns>The format.</returns>
    private static TextFormat Format(LineEnding ending)
    {
        return Format(CodePage.Utf8, Endings(ending));
    }

    /// <summary>
    /// Makes the format of a file without a byte-order mark.
    /// </summary>
    /// <param name="encoding">Its encoding.</param>
    /// <param name="endings">Its line endings.</param>
    /// <returns>The format.</returns>
    private static TextFormat Format(CodePage encoding, LineEndings endings)
    {
        return new TextFormat { Encoding = encoding, ByteOrderMark = false, LineEndings = endings };
    }

    /// <summary>
    /// Makes the line endings of a text with two lines that end the same way.
    /// </summary>
    /// <param name="ending">The ending.</param>
    /// <returns>The line endings.</returns>
    private static LineEndings Endings(LineEnding ending)
    {
        return new LineEndings([new LineEndingRun { Ending = ending, Count = new LineCount(2) }]);
    }

    /// <summary>
    /// Makes a tab with a file.
    /// </summary>
    /// <param name="format">The format a save writes.</param>
    /// <returns>The tab's snapshot.</returns>
    private static TabSnapshot Snapshot(TextFormat format)
    {
        return new TabSnapshot
        {
            Id = new TabId(Guid.NewGuid()),
            Path = new DocumentPath(@"C:\garden\plan.md"),
            Version = new TextVersion(1),
            Format = format,
            Mode = TabMode.Source,
            Cursor = new TextPosition(0),
            ScrollTop = new TextPosition(0),
            Modified = false,
            ReadOnly = false,
            Disk = DiskState.Current,
        };
    }

    #endregion Private Methods
}
