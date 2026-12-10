namespace Markpad.Adapter.Logging.Services;

using System;
using System.Collections.Generic;
using Markpad.Adapter.Logging.Entities;
using Microsoft.Extensions.Logging;

/// <summary>
/// One class's logger, which hands what it logs at Information and above to the writer. Debug and Trace are never
/// written: the log records what happened, not every step.
/// </summary>
internal sealed class FileLogger : ILogger
{
    /// <summary>
    /// The key under which a logged message's state holds its template.
    /// </summary>
    private const string TemplateKey = "{OriginalFormat}";

    /// <summary>
    /// The category, which is the full name of the class that logs.
    /// </summary>
    private readonly string _category;

    /// <summary>
    /// Writes the entries.
    /// </summary>
    private readonly LogWriter _writer;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FileLogger"/> class.
    /// </summary>
    /// <param name="category">The category, which is the full name of the class that logs.</param>
    /// <param name="writer">Writes the entries.</param>
    public FileLogger(string category, LogWriter writer)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(writer);
        this._category = category;
        this._writer = writer;
    }

    #endregion Constructors

    #region Public Methods

    /// <inheritdoc/>
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return null;
    }

    /// <inheritdoc/>
    public bool IsEnabled(LogLevel logLevel)
    {
        return logLevel is >= LogLevel.Information and < LogLevel.None;
    }

    /// <inheritdoc/>
    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        if (!this.IsEnabled(logLevel))
        {
            return;
        }

        string message = formatter(state, exception);
        this._writer.Write(new LogEntry
        {
            Level = logLevel,
            Category = this._category,
            Template = TemplateOf(state) ?? message,
            Message = message,
            Exception = exception,
        });
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets a logged message's template, which <c>LogInformation</c> and the like keep as the state's last value.
    /// </summary>
    /// <typeparam name="TState">The state's type.</typeparam>
    /// <param name="state">The state.</param>
    /// <returns>The template, or <see langword="null"/> when the state holds none.</returns>
    private static string? TemplateOf<TState>(TState state)
    {
        return state is IReadOnlyList<KeyValuePair<string, object?>> { Count: > 0 } values
            && values[^1] is { Key: TemplateKey, Value: string template }
            ? template
            : null;
    }

    #endregion Private Methods
}
