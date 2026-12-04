namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// One top-level property from a document's YAML front matter.
/// </summary>
public sealed record DocumentProperty
{
    /// <summary>
    /// Gets the property's name.
    /// </summary>
    required public PropertyName Name { get; init; }

    /// <summary>
    /// Gets the property's values: one for a single value, one per item for a list, none for an empty list.
    /// </summary>
    required public PropertyValue[] Values { get; init; }
}
