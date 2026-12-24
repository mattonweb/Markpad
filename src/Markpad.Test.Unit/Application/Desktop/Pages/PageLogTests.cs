namespace Markpad.Test.Unit.Application.Desktop.Pages;

using System;
using System.Collections.Generic;
using System.Linq;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Pages;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying what <see cref="PageLog"/> writes about the document page (PRD QUAL-4).
/// </summary>
[TestClass]
public sealed class PageLogTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a script error is written as an error with its kind and its first eight frames.
    /// </summary>
    [TestMethod]
    public void ScriptFailed_Error_WritesKindAndFirstFrames()
    {
        // Arrange (Given)
        RecordingLogger logger = new RecordingLogger();
        string[] frames = Enumerable.Range(0, 10).Select(static i => $"at step{i} (document.js:1:{i})").ToArray();

        // Act (When)
        new PageLog(logger).ScriptFailed(new PageErrorReported { Name = "TypeError", Frames = frames });

        // Assert (Then)
        Assert.HasCount(1, logger.Entries, "One entry should be written.");
        Assert.AreEqual(LogLevel.Error, logger.Entries[0].Level, "A script error should be an error.");
        Assert.AreEqual(
            "The document page's script failed with TypeError, " + string.Join("; ", frames.Take(8)) + ".",
            logger.Entries[0].Message,
            "The entry should name the kind and the first eight frames.");
    }

    /// <summary>
    /// Unit test to verify that a script error with no frames says its place is unknown.
    /// </summary>
    [TestMethod]
    public void ScriptFailed_NoFrames_SaysPlaceIsUnknown()
    {
        // Arrange (Given)
        RecordingLogger logger = new RecordingLogger();

        // Act (When)
        new PageLog(logger).ScriptFailed(new PageErrorReported { Name = "a thrown string", Frames = [] });

        // Assert (Then)
        Assert.AreEqual(
            "The document page's script failed with a thrown string, at an unknown place.",
            logger.Entries[0].Message,
            "The entry should say the place is unknown.");
    }

    /// <summary>
    /// Unit test to verify that an error the page caught is written as a warning that says what the page was doing.
    /// </summary>
    [TestMethod]
    public void ScriptFailed_CaughtError_WritesWarningWithWhatThePageWasDoing()
    {
        // Arrange (Given)
        RecordingLogger logger = new RecordingLogger();
        PageErrorReported error = new PageErrorReported
        {
            Name = "Error",
            Frames = ["at draw (render.js:1:7)"],
            Doing = "drawing a diagram",
        };

        // Act (When)
        new PageLog(logger).ScriptFailed(error);

        // Assert (Then)
        Assert.AreEqual(LogLevel.Warning, logger.Entries[0].Level, "An error the page caught should be a warning.");
        Assert.AreEqual(
            "While drawing a diagram, the document page caught Error, at draw (render.js:1:7).",
            logger.Entries[0].Message,
            "The entry should say what the page was doing.");
    }

    /// <summary>
    /// Unit test to verify that a PDF that was not written is a warning with the reason and the exception.
    /// </summary>
    [TestMethod]
    public void PdfFailed_Exception_WritesWarningWithIt()
    {
        // Arrange (Given)
        RecordingLogger logger = new RecordingLogger();
        InvalidOperationException exception = new InvalidOperationException("refused");

        // Act (When)
        new PageLog(logger).PdfFailed("WebView2 refused it.", exception);

        // Assert (Then)
        Assert.AreEqual(LogLevel.Warning, logger.Entries[0].Level, "A failed PDF should be a warning.");
        Assert.AreEqual(
            "The PDF was not written: WebView2 refused it.",
            logger.Entries[0].Message,
            "The entry should give the reason.");
        Assert.AreSame(exception, logger.Entries[0].Exception, "The entry should carry the exception.");
    }

    #endregion Public Methods

    #region Private Classes

    /// <summary>
    /// A log that keeps each entry, formatted.
    /// </summary>
    private sealed class RecordingLogger : ILogger<PageLog>
    {
        /// <summary>
        /// Gets the entries, in the order written.
        /// </summary>
        public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

        /// <inheritdoc/>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        /// <inheritdoc/>
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc/>
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            this.Entries.Add((logLevel, formatter(state, exception), exception));
    }

    #endregion Private Classes
}
