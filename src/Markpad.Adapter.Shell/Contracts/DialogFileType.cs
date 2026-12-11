namespace Markpad.Adapter.Shell.Contracts;

using System;

/// <summary>
/// One file type an Open or Save dialog offers: the name it shows and its patterns.
/// </summary>
public readonly record struct DialogFileType
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DialogFileType"/> class.
    /// </summary>
    /// <param name="name">The name the dialog shows, such as "Markdown".</param>
    /// <param name="patterns">The patterns, separated by semicolons, such as <c>*.md;*.markdown</c>.</param>
    /// <exception cref="ArgumentException">The name or the patterns are empty.</exception>
    public DialogFileType(string name, string patterns)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(patterns);
        this.Name = name;
        this.Patterns = patterns;
    }

    /// <summary>
    /// Gets the name the dialog shows.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the patterns, separated by semicolons.
    /// </summary>
    public string Patterns { get; }
}
