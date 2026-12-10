namespace Markpad.Adapter.Logging.Entities;

using System;
using Microsoft.Extensions.Logging;

/// <summary>
/// One thing Markpad logged, before it is given a time and written.
/// </summary>
internal sealed record LogEntry
{
    /// <summary>
    /// Gets how serious it is.
    /// </summary>
    required public LogLevel Level { get; init; }

    /// <summary>
    /// Gets the category, which is the full name of the class that logged it.
    /// </summary>
    required public string Category { get; init; }

    /// <summary>
    /// Gets the message's template, with its placeholders unfilled, which tells one repeated entry from another;
    /// the message itself when it has none.
    /// </summary>
    required public string Template { get; init; }

    /// <summary>
    /// Gets the message, with its placeholders filled.
    /// </summary>
    required public string Message { get; init; }

    /// <summary>
    /// Gets the exception that went with it, or <see langword="null"/> when there was none.
    /// </summary>
    public Exception? Exception { get; init; }
}
