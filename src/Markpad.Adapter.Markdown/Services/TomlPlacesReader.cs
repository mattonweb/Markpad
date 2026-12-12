namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using Tomlyn.Syntax;

/// <summary>
/// Finds where TOML front matter's top-level keys are written, from Tomlyn's syntax tree, so the page can edit them in
/// place. Only a key written once on its own line, <c>key = value</c>, is placed: a table under a <c>[header]</c> or
/// built from dotted keys is shown but never edited.
/// </summary>
/// <remarks>Tomlyn's spans end on their last character, so each end here is one past it.</remarks>
internal static class TomlPlacesReader
{
    #region Public Methods

    /// <summary>
    /// Finds where each key with no dots is written, by name.
    /// </summary>
    /// <param name="document">The syntax tree, which has no errors.</param>
    /// <param name="toml">The TOML text.</param>
    /// <returns>The places by name.</returns>
    public static Dictionary<string, PropertyPlaces> Find(DocumentSyntax document, string toml)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(toml);
        Dictionary<string, PropertyPlaces> places = new Dictionary<string, PropertyPlaces>(StringComparer.Ordinal);
        foreach (KeyValueSyntax keyValue in document.KeyValues)
        {
            if (NameOf(keyValue) is string name)
            {
                places[name] = PlacesOf(keyValue, toml);
            }
        }

        return places;
    }

    /// <summary>
    /// Gets where a new key's line goes: after the last top-level key's lines, or before the first table when there
    /// is no key.
    /// </summary>
    /// <param name="document">The syntax tree, which has no errors.</param>
    /// <param name="toml">The TOML text.</param>
    /// <returns>The start of a line.</returns>
    public static SourceOffset InsertAt(DocumentSyntax document, string toml)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(toml);
        KeyValueSyntax? last = document.KeyValues.LastOrDefault();
        if (last is not null)
        {
            SourceRange lastRange = RangeOf(last);
            return FrontMatterLines.Lines(toml, lastRange.From.Value, lastRange.To.Value).To;
        }

        TableSyntaxBase? table = document.Tables.FirstOrDefault();
        return new SourceOffset(table is null ? 0 : FrontMatterLines.LineStart(toml, RangeOf(table).From.Value));
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gets where a key with no dots is written.
    /// </summary>
    /// <param name="keyValue">The key and its value.</param>
    /// <param name="toml">The TOML text.</param>
    /// <returns>The places.</returns>
    private static PropertyPlaces PlacesOf(KeyValueSyntax keyValue, string toml)
    {
        SourceRange name = RangeOf(keyValue.Key!);
        ValueSyntax value = keyValue.Value!;
        SourceRange entry = FrontMatterLines.Lines(toml, name.From.Value, RangeOf(value).To.Value);
        return new PropertyPlaces
        {
            Name = name,
            Entry = entry,
            Value = IsEditable(value) ? RangeOf(value) : null,
            List = value is ArraySyntax array ? ListOf(array) : null,
        };
    }

    /// <summary>
    /// Gets where an array's items are written. An array is always written again whole, from bracket to bracket.
    /// </summary>
    /// <param name="array">The array.</param>
    /// <returns>Its places.</returns>
    private static ListPlaces ListOf(ArraySyntax array)
    {
        ItemPlaces[] items = array.Items
            .Select(static item => new ItemPlaces { Value = IsEditable(item.Value!) ? RangeOf(item.Value!) : null })
            .ToArray();
        return new ListPlaces
        {
            Style = ListStyle.Brackets,
            Items = items,
            Brackets = RangeOf(array),
            ItemPrefix = string.Empty,
        };
    }

    /// <summary>
    /// Tells whether the page can edit a value in place: a string on one line, a number, a boolean or a date.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when it can be edited.</returns>
    private static bool IsEditable(ValueSyntax value)
    {
        return value switch
        {
            StringValueSyntax text => text.Token?.TokenKind is TokenKind.String or TokenKind.StringLiteral,
            BooleanValueSyntax or IntegerValueSyntax or FloatValueSyntax or DateTimeValueSyntax => true,
            _ => false,
        };
    }

    /// <summary>
    /// Gets a key's name when it has no dots.
    /// </summary>
    /// <param name="keyValue">The key and its value.</param>
    /// <returns>The name, or <see langword="null"/> for a dotted key.</returns>
    private static string? NameOf(KeyValueSyntax keyValue)
    {
        KeySyntax key = keyValue.Key!;
        if (key.DotKeys.ChildrenCount > 0)
        {
            return null;
        }

        return key.Key switch
        {
            BareKeySyntax bare => bare.Key?.Text,
            StringValueSyntax quoted => quoted.Value,
            _ => null,
        };
    }

    /// <summary>
    /// Gets where a node is written.
    /// </summary>
    /// <param name="node">The node.</param>
    /// <returns>Its range, ending one past its last character.</returns>
    private static SourceRange RangeOf(SyntaxNode node)
    {
        Tomlyn.Syntax.SourceSpan span = node.Span;
        return FrontMatterLines.Range(span.Start.Offset, span.End.Offset + 1);
    }

    #endregion
}
