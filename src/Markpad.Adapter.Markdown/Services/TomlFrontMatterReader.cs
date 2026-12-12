namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Tomlyn;
using Tomlyn.Helpers;
using Tomlyn.Model;
using Tomlyn.Parsing;
using Tomlyn.Syntax;

/// <summary>
/// Reads the top-level properties of TOML front matter, the lines between a document's <c>+++</c> lines.
/// </summary>
/// <remarks>
/// The text is checked first with Tomlyn's syntax parser, which reports what TOML forbids, such as a key given twice;
/// Tomlyn's document model would quietly keep the last value. The model is then read, since it merges a table whose
/// keys are written under more than one header. Tomlyn stops at 64 levels of nesting with an exception rather than
/// overflowing the stack, so deeply nested front matter is shown as its source like any other broken front matter,
/// and the recursion here never goes deeper than that. A nested table or array is shown as inline TOML, such as
/// <c>{ name = "Ada" }</c>, and every value other than a string as TOML writes it.
/// </remarks>
internal static class TomlFrontMatterReader
{
    #region Private Fields

    /// <summary>
    /// The characters of a bare key.
    /// </summary>
    private static readonly SearchValues<char> BareKeyCharacters =
        SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-");

    #endregion

    #region Public Methods

    /// <summary>
    /// Reads the properties from the TOML between a document's <c>+++</c> lines.
    /// </summary>
    /// <param name="toml">The TOML text.</param>
    /// <returns>The top-level properties in document order, or <see langword="null"/> when the text is not valid TOML.</returns>
    public static DocumentProperty[]? Read(string toml)
    {
        return ReadPlaced(toml)?.Properties.Select(static placed => placed.Property).ToArray();
    }

    /// <summary>
    /// Reads the properties from the TOML between a document's <c>+++</c> lines, with where each key written once on
    /// its own line is written.
    /// </summary>
    /// <param name="toml">The TOML text.</param>
    /// <returns>The properties and their places, or <see langword="null"/> when the text is not valid TOML.</returns>
    public static FrontMatterReading? ReadPlaced(string toml)
    {
        ArgumentNullException.ThrowIfNull(toml);
        try
        {
            DocumentSyntax document = SyntaxParser.Parse(toml, validate: true);
            if (document.HasErrors)
            {
                return null;
            }

            TomlTable table = TomlSerializer.Deserialize<TomlTable>(toml) ?? new TomlTable();
            Dictionary<string, PropertyPlaces> places = TomlPlacesReader.Find(document, toml);
            PlacedProperty[] properties = table
                .Select(entry => new PlacedProperty
                {
                    Property = ReadProperty(entry.Key, entry.Value),
                    Places = places.GetValueOrDefault(entry.Key),
                })
                .ToArray();
            return new FrontMatterReading
            {
                Properties = properties,
                InsertAt = TomlPlacesReader.InsertAt(document, toml),
            };
        }
        catch (TomlException)
        {
            // Expected: front matter is hand-written and often broken while being typed.
            return null;
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Reads one key: a list with each item of an array or array of tables, or the single value with its type.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="value">Its value.</param>
    /// <returns>The property.</returns>
    private static DocumentProperty ReadProperty(string key, object? value)
    {
        if (value is TomlArray or TomlTableArray)
        {
            return new DocumentProperty
            {
                Name = new PropertyName(key),
                Kind = PropertyKind.List,
                Values = ((IEnumerable)value).Cast<object?>().Select(static item => new PropertyValue(TopLevelText(item)))
                    .ToArray(),
            };
        }

        return new DocumentProperty
        {
            Name = new PropertyName(key),
            Kind = PropertyKinds.OfToml(value),
            Values = [new PropertyValue(TopLevelText(value))],
        };
    }

    /// <summary>
    /// Writes a value shown on its own: a string without quotes, and anything else as TOML.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    private static string TopLevelText(object? value)
    {
        return value is string text ? text : InlineText(value);
    }

    /// <summary>
    /// Writes a value as inline TOML.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The inline TOML.</returns>
    private static string InlineText(object? value)
    {
        return value switch
        {
            string text => Quote(text),
            bool flag => TomlFormatHelper.ToString(flag),
            double number => TomlFormatHelper.ToString(number),
            TomlDateTime date => TomlFormatHelper.ToString(date),
            TomlTable table => TableText(table),
            IEnumerable items => "[" + string.Join(", ", items.Cast<object?>().Select(InlineText)) + "]",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
        };
    }

    /// <summary>
    /// Writes a table as inline TOML.
    /// </summary>
    /// <param name="table">The table.</param>
    /// <returns>The inline TOML, or <c>{}</c> for an empty table.</returns>
    private static string TableText(TomlTable table)
    {
        if (table.Count == 0)
        {
            return "{}";
        }

        return "{ " + string.Join(", ", table.Select(static entry => KeyText(entry.Key) + " = " + InlineText(entry.Value)))
            + " }";
    }

    /// <summary>
    /// Writes a key bare when TOML allows it, and quoted otherwise.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The key as TOML.</returns>
    private static string KeyText(string key)
    {
        bool bare = key.Length > 0 && key.AsSpan().IndexOfAnyExcept(BareKeyCharacters) < 0;
        return bare ? key : Quote(key);
    }

    /// <summary>
    /// Writes a string as a TOML basic string, in double quotes with escapes.
    /// </summary>
    /// <param name="value">The string.</param>
    /// <returns>The quoted string.</returns>
    private static string Quote(string value)
    {
        StringBuilder text = new StringBuilder(value.Length + 2).Append('"');
        foreach (char character in value)
        {
            text.Append(Escape(character));
        }

        return text.Append('"').ToString();
    }

    /// <summary>
    /// Escapes one character of a TOML basic string.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>The character, or its escape.</returns>
    private static string Escape(char character)
    {
        return character switch
        {
            '"' => "\\\"",
            '\\' => "\\\\",
            '\n' => "\\n",
            '\r' => "\\r",
            '\t' => "\\t",
            _ when char.IsControl(character) => "\\u" + ((int)character).ToString("X4", CultureInfo.InvariantCulture),
            _ => character.ToString(),
        };
    }

    #endregion
}
