namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Collections.Generic;
using System.IO;
using Markpad.Adapter.Markdown.Contracts;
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
    private static DocumentProperty[]? ReadRootMapping(IParser parser, string yaml)
    {
        parser.Consume<StreamStart>();
        if (!parser.TryConsume<DocumentStart>(out _) || !parser.TryConsume<MappingStart>(out _))
        {
            return null;
        }

        List<DocumentProperty> properties = new List<DocumentProperty>();
        while (!parser.TryConsume<MappingEnd>(out _))
        {
            properties.Add(ReadProperty(parser, yaml));
        }

        return properties.ToArray();
    }

    /// <summary>
    /// Reads one mapping entry: a list with each of its items, or a single value with the type its text gives it.
    /// </summary>
    /// <param name="parser">The parser, at the entry's key.</param>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>The property.</returns>
    private static DocumentProperty ReadProperty(IParser parser, string yaml)
    {
        PropertyName name = new PropertyName(ReadNodeText(parser, yaml));
        if (parser.TryConsume<SequenceStart>(out _))
        {
            return new DocumentProperty
            {
                Name = name,
                Kind = PropertyKind.List,
                Values = ReadItems(parser, yaml),
            };
        }

        PropertyKind kind = parser.Current is Scalar scalar ? PropertyKinds.OfYaml(scalar) : PropertyKind.Text;
        return new DocumentProperty
        {
            Name = name,
            Kind = kind,
            Values = [new PropertyValue(ReadNodeText(parser, yaml))],
        };
    }

    /// <summary>
    /// Reads a list's items.
    /// </summary>
    /// <param name="parser">The parser, inside the list.</param>
    /// <param name="yaml">The YAML text.</param>
    /// <returns>The items, one value each.</returns>
    private static PropertyValue[] ReadItems(IParser parser, string yaml)
    {
        List<PropertyValue> values = new List<PropertyValue>();
        while (!parser.TryConsume<SequenceEnd>(out _))
        {
            values.Add(new PropertyValue(ReadNodeText(parser, yaml)));
        }

        return values.ToArray();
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
