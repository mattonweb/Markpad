namespace Markpad.Adapter.Markdown.Services;

using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Markpad.Adapter.Markdown.Parsers;

/// <summary>
/// Reads a document's front matter and draws it as a collapsible properties table above the body, as Obsidian does,
/// instead of showing it as text. Each row carries its property's type in <c>data-property-kind</c>, which the
/// stylesheet draws as Obsidian does: an icon beside the name, a list's items as pills, <c>true</c> or <c>false</c>
/// as a checkbox.
/// </summary>
internal static class PropertiesSectionWriter
{
    #region Public Methods

    /// <summary>
    /// Reads and draws the front matter, YAML between <c>---</c> lines or TOML between <c>+++</c> lines. Front matter
    /// that cannot be read as properties is shown as its source, so a typing mistake never hides it.
    /// </summary>
    /// <param name="block">The front matter block, or <see langword="null"/> when the document has none.</param>
    /// <returns>The properties and their HTML.</returns>
    public static PropertiesSection Write(CodeBlock? block)
    {
        if (block is null)
        {
            return Empty();
        }

        string source = block.Lines.ToString();
        if (string.IsNullOrWhiteSpace(source))
        {
            return Empty();
        }

        SourceOffset position = new SourceOffset(block.Span.Start);
        bool toml = block is TomlFrontMatterBlock;
        DocumentProperty[]? properties = toml ? TomlFrontMatterReader.Read(source) : YamlFrontMatterReader.Read(source);
        if (properties is null)
        {
            return new PropertiesSection
            {
                Properties = [],
                Html = WriteSource(source, toml ? "toml" : "yaml", position),
            };
        }

        return new PropertiesSection
        {
            Properties = properties,
            Html = WriteTable(properties, position),
        };
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gives the section for a document with no front matter.
    /// </summary>
    /// <returns>No properties and no HTML.</returns>
    private static PropertiesSection Empty()
    {
        return new PropertiesSection
        {
            Properties = [],
            Html = new HtmlFragment(string.Empty),
        };
    }

    /// <summary>
    /// Draws the properties as a table, one row per property.
    /// </summary>
    /// <param name="properties">The properties.</param>
    /// <param name="position">Where the front matter starts.</param>
    /// <returns>The HTML.</returns>
    private static HtmlFragment WriteTable(DocumentProperty[] properties, SourceOffset position)
    {
        StringBuilder html = new StringBuilder();
        WriteOpening(html, position);
        html.Append("<table>\n<tbody>\n");
        foreach (DocumentProperty property in properties)
        {
            WriteRow(html, property);
        }

        html.Append("</tbody>\n</table>\n</details>\n");
        return new HtmlFragment(html.ToString());
    }

    /// <summary>
    /// Draws front matter that could not be read as its source text.
    /// </summary>
    /// <param name="source">The front matter's text.</param>
    /// <param name="language">The language it is written in, <c>yaml</c> or <c>toml</c>, for highlighting.</param>
    /// <param name="position">Where the front matter starts.</param>
    /// <returns>The HTML.</returns>
    private static HtmlFragment WriteSource(string source, string language, SourceOffset position)
    {
        StringBuilder html = new StringBuilder();
        WriteOpening(html, position);
        html.Append("<pre><code class=\"language-");
        html.Append(language);
        html.Append("\">");
        html.Append(WebUtility.HtmlEncode(source));
        html.Append("</code></pre>\n</details>\n");
        return new HtmlFragment(html.ToString());
    }

    /// <summary>
    /// Opens the collapsible section, open by default.
    /// </summary>
    /// <param name="html">The HTML being written.</param>
    /// <param name="position">Where the front matter starts.</param>
    private static void WriteOpening(StringBuilder html, SourceOffset position)
    {
        html.Append("<details class=\"markdown-properties\" open=\"\" ");
        html.Append(SourceOffsetAnnotator.AttributeName);
        html.Append("=\"");
        html.Append(position.Value.ToString(CultureInfo.InvariantCulture));
        html.Append("\">\n<summary>Properties</summary>\n");
    }

    /// <summary>
    /// Draws one property: its type, its name, then its values.
    /// </summary>
    /// <param name="html">The HTML being written.</param>
    /// <param name="property">The property.</param>
    private static void WriteRow(StringBuilder html, DocumentProperty property)
    {
        html.Append("<tr data-property-kind=\"");
        html.Append(KindName(property.Kind));
        html.Append("\">\n<th>");
        html.Append(WebUtility.HtmlEncode(property.Name.Value));
        html.Append("</th>\n<td>");
        WriteValues(html, property);
        html.Append("</td>\n</tr>\n");
    }

    /// <summary>
    /// Draws a property's values: a read-only checkbox for <c>true</c> or <c>false</c>, the word Empty for a value
    /// or list with nothing in it, as Obsidian shows one, and otherwise each value in a span of its own.
    /// </summary>
    /// <param name="html">The HTML being written.</param>
    /// <param name="property">The property.</param>
    private static void WriteValues(StringBuilder html, DocumentProperty property)
    {
        if (property.Values.All(static value => string.IsNullOrWhiteSpace(value.Value)))
        {
            html.Append("<span class=\"markdown-properties-empty\">Empty</span>");
            return;
        }

        if (property.Kind == PropertyKind.Checkbox)
        {
            string ticked = PropertyKinds.IsTicked(property.Values[0]) ? " checked=\"\"" : string.Empty;
            html.Append("<input type=\"checkbox\"").Append(ticked).Append(" disabled=\"\">");
            return;
        }

        foreach (PropertyValue value in property.Values)
        {
            html.Append("<span class=\"markdown-properties-value\">");
            html.Append(WebUtility.HtmlEncode(value.Value));
            html.Append("</span>");
        }
    }

    /// <summary>
    /// Names a property type as the stylesheet knows it.
    /// </summary>
    /// <param name="kind">The type.</param>
    /// <returns>The name, in lower case.</returns>
    private static string KindName(PropertyKind kind)
    {
        return kind switch
        {
            PropertyKind.List => "list",
            PropertyKind.Number => "number",
            PropertyKind.Checkbox => "checkbox",
            PropertyKind.Date => "date",
            PropertyKind.DateTime => "datetime",
            _ => "text",
        };
    }

    #endregion
}
