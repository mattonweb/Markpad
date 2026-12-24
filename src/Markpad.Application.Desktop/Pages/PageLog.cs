namespace Markpad.Application.Desktop.Pages;

using System;
using System.Linq;
using Markpad.Application.Desktop.Bridge;
using Microsoft.Extensions.Logging;

/// <summary>
/// Logs what goes wrong in the document page and the WebView that holds it (PRD QUAL-4): the page's own script
/// errors, which the page reports, and the failures the host turns into notices or recovers from by itself, which
/// would otherwise leave no trace.
/// </summary>
internal sealed class PageLog
{
    /// <summary>
    /// The most frames of a page error that are written.
    /// </summary>
    private const int MostFrames = 8;

    /// <summary>
    /// The log.
    /// </summary>
    private readonly ILogger<PageLog> _logger;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="PageLog"/> class.
    /// </summary>
    /// <param name="logger">The log.</param>
    public PageLog(ILogger<PageLog> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        this._logger = logger;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Logs an error the page's scripts threw, with its kind and where it was thrown: as an error when nothing caught
    /// it, and as a warning, with what the page was doing, when the page caught it and recovered. The entry is written
    /// as finished text, with no template: the log counts an entry whose template it wrote within the last minute as a
    /// repeat, and every page error would share one template, so a second, different error would only be counted. As
    /// text, the same error repeated is still counted, and a different one is written.
    /// </summary>
    /// <param name="error">The page's report.</param>
    public void ScriptFailed(PageErrorReported error)
    {
        ArgumentNullException.ThrowIfNull(error);
        string frames = error.Frames.Length == 0
            ? "at an unknown place"
            : string.Join("; ", error.Frames.Take(MostFrames));
        string failure = error.Doing is null
            ? "The document page's script failed with"
            : $"While {error.Doing}, the document page caught";
        this._logger.Log(
            error.Doing is null ? LogLevel.Error : LogLevel.Warning,
            default,
            $"{failure} {error.Name}, {frames}.",
            null,
            static (text, _) => text);
    }

    /// <summary>
    /// Logs a PDF the WebView did not write, which the notice bar reports to the user.
    /// </summary>
    /// <param name="reason">Why, as the WebView or the wait for it says.</param>
    /// <param name="exception">The exception the WebView threw, if it threw one.</param>
    public void PdfFailed(string reason, Exception? exception = null)
    {
        this._logger.LogWarning(exception, "The PDF was not written: {Reason}", reason);
    }

    /// <summary>
    /// Logs a print copy the page did not make in time, which the notice bar reports to the user.
    /// </summary>
    /// <param name="timeout">How long the host waited.</param>
    public void PrintCopyNotReady(TimeSpan timeout)
    {
        this._logger.LogWarning(
            "The document page did not make its print copy within {Seconds} seconds.",
            timeout.TotalSeconds);
    }

    /// <summary>
    /// Logs the end of the page's process, after which the host loads the page again.
    /// </summary>
    public void ProcessEnded()
    {
        this._logger.LogWarning("The document page's process ended, and Markpad loaded the page again.");
    }

    #endregion Public Methods
}
