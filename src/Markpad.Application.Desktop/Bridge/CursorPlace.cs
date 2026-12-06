namespace Markpad.Application.Desktop.Bridge;

using System;

/// <summary>
/// Where the cursor is, as the status bar shows it: a line and a column, each counted from 1.
/// </summary>
internal readonly record struct CursorPlace
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CursorPlace"/> class.
    /// </summary>
    /// <param name="line">The line, from 1.</param>
    /// <param name="column">The column, from 1, in characters from the start of the line.</param>
    public CursorPlace(int line, int column)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(line);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(column);
        this.Line = line;
        this.Column = column;
    }

    /// <summary>
    /// Gets the line, from 1.
    /// </summary>
    public int Line { get; }

    /// <summary>
    /// Gets the column, from 1.
    /// </summary>
    public int Column { get; }
}
