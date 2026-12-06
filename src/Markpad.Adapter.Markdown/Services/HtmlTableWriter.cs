namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using AngleSharp.Dom;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Writes a pasted table as a Markdown pipe table, its first row the header. A table used only to lay a page out,
/// with one cell or with tables inside it, is written as the blocks in its cells instead.
/// </summary>
internal static class HtmlTableWriter
{
    #region Public Methods

    /// <summary>
    /// Writes a table.
    /// </summary>
    /// <param name="table">The <c>table</c> element.</param>
    /// <returns>The pipe table, the blocks of a layout table, or nothing for a table with no cells.</returns>
    public static IEnumerable<MarkdownBlock> Write(IElement table)
    {
        ArgumentNullException.ThrowIfNull(table);
        IElement[] rows = [.. table.QuerySelectorAll("tr").Where(row => row.Closest("table") == table)];
        IElement[][] cells = [.. rows.Select(static row => Cells(row))];
        int columns = cells.Select(static row => row.Length).DefaultIfEmpty(0).Max();
        if (IsLayout(table, cells))
        {
            return cells.SelectMany(static row => row).SelectMany(static cell => HtmlBlockWriter.Blocks(cell));
        }

        return columns == 0
            ? []
            : [new MarkdownBlock { Text = PipeTable(cells, columns), Kind = MarkdownBlockKind.Other }];
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets a row's cells.
    /// </summary>
    /// <param name="row">The <c>tr</c> element.</param>
    /// <returns>Its <c>th</c> and <c>td</c> elements.</returns>
    private static IElement[] Cells(IElement row)
    {
        return [.. row.Children.Where(static cell => cell.LocalName is "td" or "th")];
    }

    /// <summary>
    /// Tells whether a table only lays a page out: one cell, or tables inside it.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="cells">Its cells, by row.</param>
    /// <returns>Whether it does.</returns>
    private static bool IsLayout(IElement table, IElement[][] cells)
    {
        return cells.Sum(static row => row.Length) == 1 || table.QuerySelector("table") is not null;
    }

    /// <summary>
    /// Writes the pipe table: the header row, the delimiter row and the rest, each row padded to every column.
    /// </summary>
    /// <param name="cells">The cells, by row.</param>
    /// <param name="columns">The number of columns.</param>
    /// <returns>The table's lines.</returns>
    private static string PipeTable(IElement[][] cells, int columns)
    {
        List<string> lines = [Row(cells[0].Select(static cell => Cell(cell)), columns)];
        lines.Add(Row(Enumerable.Repeat("---", columns), columns));
        lines.AddRange(cells.Skip(1).Select(row => Row(row.Select(static cell => Cell(cell)), columns)));
        return string.Join("\n", lines);
    }

    /// <summary>
    /// Writes one row.
    /// </summary>
    /// <param name="cells">The row's cells, as Markdown.</param>
    /// <param name="columns">The number of columns.</param>
    /// <returns>The row.</returns>
    private static string Row(IEnumerable<string> cells, int columns)
    {
        string[] padded = [.. cells.Concat(Enumerable.Repeat(string.Empty, columns)).Take(columns)];
        return "| " + string.Join(" | ", padded) + " |";
    }

    /// <summary>
    /// Writes one cell on one line, its pipes escaped.
    /// </summary>
    /// <param name="cell">The <c>td</c> or <c>th</c> element.</param>
    /// <returns>The cell's Markdown.</returns>
    private static string Cell(IElement cell)
    {
        return HtmlInlineWriter.WriteLine(cell).Replace("|", "\\|", StringComparison.Ordinal);
    }

    #endregion Private Methods
}
