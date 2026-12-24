namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the format <see cref="NewFileFormats"/> gives new files (PRD EDIT-17).
/// </summary>
[TestClass]
public sealed class NewFileFormatsTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that each encoding gives its code page, with a byte-order mark for all but plain UTF-8.
    /// </summary>
    /// <param name="index">The encoding's place in the settings window's list.</param>
    /// <param name="page">The code page expected.</param>
    /// <param name="mark">Whether a byte-order mark is expected.</param>
    [TestMethod]
    [DataRow(0, 65001, false)]
    [DataRow(1, 65001, true)]
    [DataRow(2, 1200, true)]
    [DataRow(3, 1201, true)]
    public void FormatFor_Encoding_GivesPageAndMark(int index, int page, bool mark)
    {
        // Arrange (Given)
        AppSettings settings = Settings(index, 0);

        // Act (When)
        FormatChoice format = NewFileFormats.FormatFor(settings);

        // Assert (Then)
        Assert.AreEqual(new CodePage(page), format.Encoding, "The code page should be the encoding's.");
        Assert.AreEqual(mark, format.ByteOrderMark, "Only plain UTF-8 should have no byte-order mark.");
    }

    /// <summary>
    /// Unit test to verify that each line-ending choice gives its ending.
    /// </summary>
    /// <param name="index">The choice's place in the settings window's list.</param>
    /// <param name="ending">The ending expected.</param>
    [TestMethod]
    [DataRow(0, LineEnding.CarriageReturnLineFeed)]
    [DataRow(1, LineEnding.LineFeed)]
    public void FormatFor_LineEnding_GivesIt(int index, LineEnding ending)
    {
        // Arrange (Given)
        AppSettings settings = Settings(0, index);

        // Act (When)
        FormatChoice format = NewFileFormats.FormatFor(settings);

        // Assert (Then)
        Assert.AreEqual(ending, format.LineEnding, "The ending should be the one chosen.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Makes the settings the settings window builds from two choices.
    /// </summary>
    /// <param name="encoding">The encoding's place in its list.</param>
    /// <param name="ending">The line ending's place in its list.</param>
    /// <returns>The settings.</returns>
    private static AppSettings Settings(int encoding, int ending)
    {
        SettingsViewModel window = new SettingsViewModel(AppSettings.Default)
        {
            NewFileEncodingIndex = encoding,
            NewFileLineEndingIndex = ending,
        };
        return window.Build() ?? AppSettings.Default;
    }

    #endregion Private Methods
}
