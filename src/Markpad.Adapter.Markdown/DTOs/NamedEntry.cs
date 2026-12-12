namespace Markpad.Adapter.Markdown.DTOs;

using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// A front matter entry's name as it is being read, with where its key is written when the entry is placed.
/// </summary>
internal readonly record struct NamedEntry
{
    /// <summary>
    /// Gets the entry's name.
    /// </summary>
    required public PropertyName Name { get; init; }

    /// <summary>
    /// Gets where its key is written, with its quotes; <see langword="null"/> when the entry is not placed.
    /// </summary>
    public SourceRange? Key { get; init; }
}
