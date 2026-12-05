namespace Markpad.Adapter.Markdown.DTOs;

using System;
using System.Collections.Frozen;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Every file under a vault root, by file name, and when the index was built (docs/SDD.md section 4.2).
/// </summary>
internal sealed record FileNameIndex
{
    /// <summary>
    /// Gets the files with each name, compared without case, nearest the root first and then in alphabetical order.
    /// </summary>
    required public FrozenDictionary<string, FilePath[]> Files { get; init; }

    /// <summary>
    /// Gets when the index was built.
    /// </summary>
    required public DateTimeOffset BuiltAt { get; init; }
}
