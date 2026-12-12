namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.DTOs;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

/// <summary>
/// Reads the top-level properties of YAML front matter.
/// </summary>
/// <remarks>
/// This reads YamlDotNet's event stream rather than loading its document model. The document model recurses once per
/// level of nesting, so twenty thousand <c>[</c> in a row, about 40 KB of front matter, overflow the stack and end
/// the process, which no <c>catch</c> can stop. The parser and the event loop here do not recurse.
/// </remarks>
internal static class YamlFrontMatterReader
{
    #region Public Methods

    /// <summary>
    /// Reads the properties from the YAML between a document's <c>---</c> lines.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>
    /// The top-level properties in document order, or <see langword="null"/> when the text is not valid YAML or is not
    /// a mapping.
    /// </returns>
    public static DocumentProperty[]? Read(string yaml)
    {
        return ReadPlaced(yaml)?.Properties.Select(static placed => placed.Property).ToArray();
    }

    /// <summary>
    /// Reads the properties from the YAML between a document's <c>---</c> lines, with where each is written. A
    /// mapping written in braces, <c>{a: 1}</c>, is read but has no places, since a new line cannot go inside it.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>
    /// The properties and their places, or <see langword="null"/> when the text is not valid YAML or is not a mapping.
    /// </returns>
    public static FrontMatterReading? ReadPlaced(string yaml)
    {
        ArgumentNullException.ThrowIfNull(yaml);
        using (StringReader reader = new StringReader(yaml))
        {
            try
            {
                return ReadRootMapping(new Parser(reader), yaml);
            }
            catch (YamlException)
            {
                // Expected: front matter is hand-written and often broken while being typed.
                return null;
            }
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Reads the document's root mapping, one property per entry.
    /// </summary>
    /// <param name="parser">The parser, at the start of the stream.</param>
    /// <param name="yaml">The YAML text, for nested values shown as source.</param>
    /// <returns>The properties, or <see langword="null"/> when the root is not a mapping.</returns>
    private static FrontMatterReading? ReadRootMapping(IParser parser, string yaml)
    {
        parser.Consume<StreamStart>();
        if (!parser.TryConsume<DocumentStart>(out _) || !parser.TryConsume<MappingStart>(out MappingStart? root))
        {
            return null;
        }

        bool placed = root.Style != MappingStyle.Flow;
        List<PlacedProperty> properties = new List<PlacedProperty>();
        while (!parser.TryConsume<MappingEnd>(out _))
        {
            properties.Add(ReadProperty(parser, yaml, placed));
        }

        int contentEnd = FrontMatterLines.ContentEnd(yaml);
        return new FrontMatterReading
        {
            Properties = properties.ToArray(),
            InsertAt = placed
                ? new SourceOffset(FrontMatterLines.NextLineStart(yaml, Math.Max(contentEnd - 1, 0)))
                : null,
        };
    }

    /// <summary>
    /// Reads one mapping entry: a list with each of its items, or a single value with the type its text gives it.
    /// </summary>
    /// <param name="parser">The parser, at the entry's key.</param>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="placed">Whether to note where the entry is written.</param>
    /// <returns>The property.</returns>
    private static PlacedProperty ReadProperty(IParser parser, string yaml, bool placed)
    {
        SourceRange? key = placed && parser.Current is Scalar scalar ? RangeOf(scalar) : null;
        PropertyName name = new PropertyName(ReadNodeText(parser, yaml));
        if (parser.TryConsume<SequenceStart>(out SequenceStart? list))
        {
            return ReadList(parser, yaml, new NamedEntry { Name = name, Key = key }, list);
        }

        return ReadSingle(parser, yaml, new NamedEntry { Name = name, Key = key });
    }

    /// <summary>
    /// Reads an entry with one value, typed by its text.
    /// </summary>
    /// <param name="parser">The parser, at the value.</param>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="entry">The entry's name, and where it is written when the entry is placed.</param>
    /// <returns>The property.</returns>
    private static PlacedProperty ReadSingle(IParser parser, string yaml, NamedEntry entry)
    {
        Scalar? scalar = parser.Current as Scalar;
        DocumentProperty property = new DocumentProperty
        {
            Name = entry.Name,
            Kind = scalar is null ? PropertyKind.Text : PropertyKinds.OfYaml(scalar),
            Values = [new PropertyValue(ReadNodeText(parser, yaml))],
        };
        if (entry.Key is not SourceRange key)
        {
            return new PlacedProperty { Property = property };
        }

        PropertyPlaces places = new PropertyPlaces
        {
            Name = key,
            Entry = EntryOf(parser, yaml, key),
            Value = EditableRange(scalar, yaml),
        };
        return new PlacedProperty { Property = property, Places = places };
    }

    /// <summary>
    /// Reads a list entry's items. In a list of dashed lines, each item on one line can be removed with its line, and
    /// a new item can follow the last when that item is on one line.
    /// </summary>
    /// <param name="parser">The parser, inside the list.</param>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="entry">The entry's name, and where it is written when the entry is placed.</param>
    /// <param name="list">The list's start.</param>
    /// <returns>The property.</returns>
    private static PlacedProperty ReadList(IParser parser, string yaml, NamedEntry entry, SequenceStart list)
    {
        bool brackets = list.Style == SequenceStyle.Flow;
        List<PropertyValue> values = new List<PropertyValue>();
        List<ItemPlaces> items = new List<ItemPlaces>();
        while (parser.Current is not SequenceEnd)
        {
            SourceRange? value = EditableRange(parser.Current as Scalar, yaml);
            values.Add(new PropertyValue(ReadNodeText(parser, yaml)));
            SourceRange? line = brackets || value is not SourceRange item ? null : LinesOf(yaml, item);
            items.Add(new ItemPlaces { Value = value, Entry = line });
        }

        SequenceEnd closing = parser.Consume<SequenceEnd>();
        DocumentProperty property = new DocumentProperty
        {
            Name = entry.Name,
            Kind = PropertyKind.List,
            Values = [.. values],
        };
        if (entry.Key is not SourceRange key)
        {
            return new PlacedProperty { Property = property };
        }

        int start = IndexOf(list.Start);
        int lineStart = FrontMatterLines.LineStart(yaml, start);
        ListPlaces places = new ListPlaces
        {
            Style = brackets ? ListStyle.Brackets : ListStyle.Lines,
            Items = [.. items],
            Brackets = brackets ? FrontMatterLines.Range(start, IndexOf(closing.Start) + 1) : null,
            InsertAt = brackets || items.Count == 0 || items[^1].Entry is not SourceRange last ? null : last.To,
            ItemPrefix = brackets ? string.Empty : yaml[lineStart..start] + "- ",
        };
        PropertyPlaces placed = new PropertyPlaces
        {
            Name = key,
            Entry = EntryOf(parser, yaml, key),
            List = places,
        };
        return new PlacedProperty { Property = property, Places = placed };
    }

    /// <summary>
    /// Gets an entry's whole lines, once its value is read: from its key's line to the line before the next key, or
    /// to the end of the text's content for the last entry.
    /// </summary>
    /// <param name="parser">The parser, at the next key or the mapping's end.</param>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="key">Where the entry's key is written.</param>
    /// <returns>The entry's lines.</returns>
    private static SourceRange EntryOf(IParser parser, string yaml, SourceRange key)
    {
        int start = FrontMatterLines.LineStart(yaml, key.From.Value);
        if (parser.Current is MappingEnd)
        {
            int contentEnd = FrontMatterLines.ContentEnd(yaml);
            return FrontMatterLines.Range(start, FrontMatterLines.NextLineStart(yaml, Math.Max(contentEnd - 1, 0)));
        }

        ParsingEvent next = parser.Current!;
        return FrontMatterLines.Range(start, FrontMatterLines.LineStart(yaml, IndexOf(next.Start)));
    }

    /// <summary>
    /// Gets where a scalar is written when the page can edit it in place: a plain or quoted scalar on one line, with no
    /// tag or anchor.
    /// </summary>
    /// <param name="scalar">The scalar, or <see langword="null"/> for any other node.</param>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>Its range, with its quotes, or <see langword="null"/> when it is not editable.</returns>
    private static SourceRange? EditableRange(Scalar? scalar, string yaml)
    {
        if (scalar is not { Tag.IsEmpty: true, Anchor.IsEmpty: true } || scalar.Style is ScalarStyle.Literal
            || scalar.Style is ScalarStyle.Folded)
        {
            return null;
        }

        SourceRange range = RangeOf(scalar);
        return FrontMatterLines.IsOneLine(yaml, range.From.Value, range.To.Value) ? range : null;
    }

    /// <summary>
    /// Gets a range's whole lines.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="range">The range.</param>
    /// <returns>The lines, each with its newline.</returns>
    private static SourceRange LinesOf(string yaml, SourceRange range)
    {
        return FrontMatterLines.Lines(yaml, range.From.Value, range.To.Value);
    }

    /// <summary>
    /// Gets where a scalar is written, with its quotes.
    /// </summary>
    /// <param name="scalar">The scalar.</param>
    /// <returns>The range.</returns>
    private static SourceRange RangeOf(Scalar scalar)
    {
        return FrontMatterLines.Range(IndexOf(scalar.Start), IndexOf(scalar.End));
    }

    /// <summary>
    /// Gets a mark's index into the text.
    /// </summary>
    /// <param name="mark">The mark.</param>
    /// <returns>The index.</returns>
    private static int IndexOf(Mark mark)
    {
        return checked((int)mark.Index);
    }

    /// <summary>
    /// Reads one node as text: a scalar's value, an alias as <c>*name</c>, or a nested mapping or list as its source.
    /// </summary>
    /// <param name="parser">The parser, at the node.</param>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>The text.</returns>
    private static string ReadNodeText(IParser parser, string yaml)
    {
        if (parser.TryConsume<Scalar>(out Scalar? scalar))
        {
            return scalar.Value;
        }

        if (parser.TryConsume<AnchorAlias>(out AnchorAlias? alias))
        {
            return "*" + alias.Value.ToString();
        }

        return ReadSourceText(parser, yaml);
    }

    /// <summary>
    /// Skips a nested mapping or list, however deep, and returns the YAML it was written as.
    /// </summary>
    /// <param name="parser">The parser, at the start of the node.</param>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>The node's source text.</returns>
    private static string ReadSourceText(IParser parser, string yaml)
    {
        ParsingEvent first = parser.Consume<ParsingEvent>();
        ParsingEvent last = first;
        int depth = first.NestingIncrease;
        while (depth > 0)
        {
            last = parser.Consume<ParsingEvent>();
            depth += last.NestingIncrease;
        }

        // A closing event is marked where its token starts: on the ']' or '}' of a flow collection, which belongs to
        // the node, and on the next key for a block collection, which does not.
        int start = checked((int)first.Start.Index);
        int end = checked((int)last.Start.Index) + (IsFlowCollection(first) ? 1 : 0);
        string text = yaml.Substring(start, end - start);
        return text.TrimEnd();
    }

    /// <summary>
    /// Tells whether an event opens a collection written in brackets, such as <c>[a, b]</c> or <c>{a: 1}</c>.
    /// </summary>
    /// <param name="parsingEvent">The opening event.</param>
    /// <returns><see langword="true"/> for a bracketed collection.</returns>
    private static bool IsFlowCollection(ParsingEvent parsingEvent)
    {
        return parsingEvent is MappingStart { Style: MappingStyle.Flow } or SequenceStart { Style: SequenceStyle.Flow };
    }

    #endregion
}
