namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using Markdig.Extensions.Tables;
using Markdig.Renderers.Html;
using Markdig.Syntax;

/// <summary>
/// Writes table column alignment as an <c>align</c> attribute on each cell, as GitHub does, instead of the
/// <c>style="text-align: ..."</c> Markdig writes.
/// </summary>
/// <remarks>
/// The rendered table then matches GitHub's markup, and the sanitizer can remove every <c>style</c> attribute
/// instead of parsing CSS to keep one property.
/// </remarks>
internal static class TableAlignmentConverter
{
    #region Public Methods

    /// <summary>
    /// Moves every table's column alignment onto its cells, so Markdig writes none of its own.
    /// </summary>
    /// <param name="document">The parsed document.</param>
    public static void Convert(MarkdownDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        foreach (Table table in document.Descendants<Table>())
        {
            ConvertTable(table);
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Moves one table's column alignment onto its cells, then clears it from the columns.
    /// </summary>
    /// <param name="table">The table.</param>
    private static void ConvertTable(Table table)
    {
        List<TableColumnDefinition> columns = table.ColumnDefinitions;
        foreach (TableRow row in table.OfType<TableRow>())
        {
            ConvertRow(row, columns);
        }

        foreach (TableColumnDefinition column in columns)
        {
            column.Alignment = null;
        }
    }

    /// <summary>
    /// Gives each cell in a row its column's alignment.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <param name="columns">The table's columns.</param>
    private static void ConvertRow(TableRow row, List<TableColumnDefinition> columns)
    {
        TableCell[] cells = row.OfType<TableCell>().ToArray();
        for (int position = 0; position < cells.Length; position++)
        {
            TableColumnDefinition? column = ColumnOf(cells[position], position, columns);
            AddAlign(cells[position], column?.Alignment);
        }
    }

    /// <summary>
    /// Finds the column a cell belongs to, the way Markdig's table renderer does: by the cell's column index when
    /// Markdig recorded one, by its position in the row otherwise, and the last column for a row longer than the
    /// header.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <param name="position">The cell's position in its row.</param>
    /// <param name="columns">The table's columns.</param>
    /// <returns>The column, or <see langword="null"/> when the table has none.</returns>
    private static TableColumnDefinition? ColumnOf(TableCell cell, int position, List<TableColumnDefinition> columns)
    {
        if (columns.Count == 0)
        {
            return null;
        }

        int index = cell.ColumnIndex >= 0 && cell.ColumnIndex < columns.Count ? cell.ColumnIndex : position;
        return columns[Math.Min(index, columns.Count - 1)];
    }

    /// <summary>
    /// Adds the <c>align</c> attribute for an alignment.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <param name="alignment">The alignment, or <see langword="null"/> for none.</param>
    private static void AddAlign(TableCell cell, TableColumnAlign? alignment)
    {
        if (alignment is null)
        {
            return;
        }

        HtmlAttributes attributes = cell.GetAttributes();
        attributes.AddProperty("align", NameOf(alignment.Value));
    }

    /// <summary>
    /// Gives the HTML name of an alignment.
    /// </summary>
    /// <param name="alignment">The alignment.</param>
    /// <returns><c>left</c>, <c>center</c> or <c>right</c>.</returns>
    private static string NameOf(TableColumnAlign alignment)
    {
        return alignment switch
        {
            TableColumnAlign.Center =>
                "center",
            TableColumnAlign.Right =>
                "right",
            _ =>
                "left",
        };
    }

    #endregion
}
