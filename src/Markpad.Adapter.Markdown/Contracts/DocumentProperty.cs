namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// One top-level property from a document's front matter, YAML or TOML.
/// </summary>
public sealed record DocumentProperty
{
    /// <summary>
    /// Gets the property's name.
    /// </summary>
    required public PropertyName Name { get; init; }

    /// <summary>
    /// Gets the type its value was read as, which decides how it is drawn.
    /// </summary>
    required public PropertyKind Kind { get; init; }

    /// <summary>
    /// Gets the property's values: one for a single value, one per item for a list, none for an empty list.
    /// </summary>
    required public PropertyValue[] Values { get; init; }
}
