namespace Markpad.Adapter.Markdown.Services;

using System.Globalization;
using System.Net;
using System.Text;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Writes where front matter properties are written into the Live Preview block's HTML, as <c>data-</c> attributes the
/// page reads to edit them in place. Each offset counts from the block's start, the first character of its opening
/// fence, where the page finds the widget; a range is written <c>from,to</c>.
/// </summary>
/// <remarks>
/// The section carries <c>data-format</c> (<c>yaml</c> or <c>toml</c>); <c>data-content-range</c>, the front matter's
/// text between its fences, and <c>data-content-hash</c>, that text's FNV-1a hash over its UTF-16 code units as eight
/// hexadecimal digits, which the page checks before each edit, so an edit made while a newer map is on its way is
/// dropped rather than written at offsets the text has outgrown; and <c>data-insert-at</c>, the start of the line a new
/// property goes on, when one can go in. A placed row carries <c>data-name-range</c> and <c>data-entry-range</c>, its whole lines;
/// <c>data-value-range</c> when its single value can be edited, empty for a YAML property with no value; and for a
/// list <c>data-list</c> (<c>lines</c> or <c>brackets</c>), with <c>data-list-range</c> for brackets, or
/// <c>data-item-insert-at</c> and <c>data-item-prefix</c> for lines. Each editable item carries its own
/// <c>data-value-range</c>, and in a list of lines its <c>data-entry-range</c>. A row with none of these is shown only.
/// </remarks>
internal static class PropertyPlacesWriter
{
    #region Public Methods

    /// <summary>
    /// Writes the section's attributes.
    /// </summary>
    /// <param name="html">The HTML being written, inside the section's opening tag.</param>
    /// <param name="reading">The properties read.</param>
    /// <param name="source">The front matter text the properties were read from.</param>
    /// <param name="shift">How far the front matter text starts from the block's start.</param>
    /// <param name="toml">Whether the front matter is TOML.</param>
    public static void WriteSection(StringBuilder html, FrontMatterReading reading, string source, int shift, bool toml)
    {
        html.Append(toml ? " data-format=\"toml\"" : " data-format=\"yaml\"");
        WriteRange(html, "data-content-range", FrontMatterLines.Range(0, source.Length), shift);
        html.Append(" data-content-hash=\"").Append(HashOf(source)).Append('"');
        if (reading.InsertAt is { } insertAt)
        {
            WriteOffset(html, "data-insert-at", insertAt, shift);
        }
    }

    /// <summary>
    /// Writes a row's attributes, when its property is placed.
    /// </summary>
    /// <param name="html">The HTML being written, inside the row's opening tag.</param>
    /// <param name="places">Where the property is written, or <see langword="null"/> when it is shown only.</param>
    /// <param name="shift">How far the front matter text starts from the block's start.</param>
    public static void WriteRow(StringBuilder html, PropertyPlaces? places, int shift)
    {
        if (places is null)
        {
            return;
        }

        WriteRange(html, "data-name-range", places.Name, shift);
        WriteRange(html, "data-entry-range", places.Entry, shift);
        WriteRange(html, "data-value-range", places.Value, shift);
        if (places.List is { } list)
        {
            WriteList(html, list, shift);
        }
    }

    /// <summary>
    /// Writes one list item's attributes, when it can be edited.
    /// </summary>
    /// <param name="html">The HTML being written, inside the item's opening tag.</param>
    /// <param name="places">Where the property is written, or <see langword="null"/> when it is shown only.</param>
    /// <param name="index">The item's position in the list.</param>
    /// <param name="shift">How far the front matter text starts from the block's start.</param>
    public static void WriteItem(StringBuilder html, PropertyPlaces? places, int index, int shift)
    {
        if (places?.List is not { } list || index >= list.Items.Length)
        {
            return;
        }

        ItemPlaces item = list.Items[index];
        WriteRange(html, "data-value-range", item.Value, shift);
        WriteRange(html, "data-entry-range", item.Entry, shift);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Hashes text with 32-bit FNV-1a over its UTF-16 code units, as the page does.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The hash, as eight lower-case hexadecimal digits.</returns>
    private static string HashOf(string text)
    {
        uint hash = 2166136261;
        foreach (char unit in text)
        {
            hash = unchecked((hash ^ unit) * 16777619);
        }

        return hash.ToString("x8", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Writes a list's attributes.
    /// </summary>
    /// <param name="html">The HTML being written.</param>
    /// <param name="list">Where the list is written.</param>
    /// <param name="shift">How far the front matter text starts from the block's start.</param>
    private static void WriteList(StringBuilder html, ListPlaces list, int shift)
    {
        html.Append(list.Style == ListStyle.Brackets ? " data-list=\"brackets\"" : " data-list=\"lines\"");
        WriteRange(html, "data-list-range", list.Brackets, shift);
        if (list.InsertAt is { } insertAt)
        {
            WriteOffset(html, "data-item-insert-at", insertAt, shift);
            html.Append(" data-item-prefix=\"").Append(WebUtility.HtmlEncode(list.ItemPrefix)).Append('"');
        }
    }

    /// <summary>
    /// Writes a range attribute, when there is a range.
    /// </summary>
    /// <param name="html">The HTML being written.</param>
    /// <param name="name">The attribute's name.</param>
    /// <param name="range">The range, as offsets into the front matter text.</param>
    /// <param name="shift">How far the front matter text starts from the block's start.</param>
    private static void WriteRange(StringBuilder html, string name, SourceRange? range, int shift)
    {
        if (range is not SourceRange written)
        {
            return;
        }

        html.Append(' ').Append(name).Append("=\"");
        html.Append((written.From.Value + shift).ToString(CultureInfo.InvariantCulture)).Append(',');
        html.Append((written.To.Value + shift).ToString(CultureInfo.InvariantCulture)).Append('"');
    }

    /// <summary>
    /// Writes an offset attribute.
    /// </summary>
    /// <param name="html">The HTML being written.</param>
    /// <param name="name">The attribute's name.</param>
    /// <param name="offset">The offset into the front matter text.</param>
    /// <param name="shift">How far the front matter text starts from the block's start.</param>
    private static void WriteOffset(StringBuilder html, string name, SourceOffset offset, int shift)
    {
        html.Append(' ').Append(name).Append("=\"");
        html.Append((offset.Value + shift).ToString(CultureInfo.InvariantCulture)).Append('"');
    }

    #endregion
}
