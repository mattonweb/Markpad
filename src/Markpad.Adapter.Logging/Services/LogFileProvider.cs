namespace Markpad.Adapter.Logging.Services;

using System;
using Microsoft.Extensions.Logging;

/// <summary>
/// Gives each class a logger that writes to the log files, and writes the repeats still being counted when the app's
/// services are disposed as Markpad quits.
/// </summary>
internal sealed class LogFileProvider : ILoggerProvider
{
    /// <summary>
    /// Writes the entries.
    /// </summary>
    private readonly LogWriter _writer;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="LogFileProvider"/> class.
    /// </summary>
    /// <param name="writer">Writes the entries.</param>
    public LogFileProvider(LogWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        this._writer = writer;
    }

    #endregion Constructors

    #region Public Methods

    /// <inheritdoc/>
    public ILogger CreateLogger(string categoryName)
    {
        return new FileLogger(categoryName, this._writer);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        this._writer.Finish();
    }

    #endregion Public Methods
}
