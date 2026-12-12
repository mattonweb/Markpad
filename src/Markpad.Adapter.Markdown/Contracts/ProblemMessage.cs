namespace Markpad.Adapter.Markdown.Contracts;

using System;

/// <summary>
/// What is wrong with a data file's text at one place, as its parser words it.
/// </summary>
public readonly record struct ProblemMessage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ProblemMessage"/> class.
    /// </summary>
    /// <param name="value">The message.</param>
    public ProblemMessage(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the message.
    /// </summary>
    public string Value { get; }
}
