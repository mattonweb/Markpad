namespace Markpad.Application.Desktop.Bridge;

using System;

/// <summary>
/// A new table's size, as the toolbar's size picker chose it: its columns, and its rows with the header row counted.
/// </summary>
internal readonly record struct TableSize
{
    /// <summary>
    /// The most columns or rows the picker offers, which the page also keeps a table within.
    /// </summary>
    public const int Largest = 8;

    /// <summary>
    /// Initializes a new instance of the <see cref="TableSize"/> class.
    /// </summary>
    /// <param name="columns">The columns, from 1 to <see cref="Largest"/>.</param>
    /// <param name="rows">The rows with the header counted, from 1 to <see cref="Largest"/>.</param>
    public TableSize(int columns, int rows)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(columns, Largest);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rows, Largest);
        this.Columns = columns;
        this.Rows = rows;
    }

    /// <summary>
    /// Gets the columns.
    /// </summary>
    public int Columns { get; }

    /// <summary>
    /// Gets the rows, the header counted.
    /// </summary>
    public int Rows { get; }
}
