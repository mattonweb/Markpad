namespace Markpad.Adapter.Markdown.Contracts;

using System;
using System.Linq;

/// <summary>
/// A file's path inside a set of web assets, such as <c>render.js</c> or <c>fonts/KaTeX_Main-Regular.woff2</c>:
/// segments of letters, digits, periods, hyphens and underscores, separated by <c>/</c>. A segment cannot start with
/// a period, so no path can climb out of its set.
/// </summary>
public readonly record struct AssetPath
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AssetPath"/> class.
    /// </summary>
    /// <param name="value">The path, relative to the set's root.</param>
    public AssetPath(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!value.Split('/').All(IsSegment))
        {
            throw new ArgumentException($"'{value}' is not an asset path.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the path.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Decides whether text is one segment of an asset path.
    /// </summary>
    /// <param name="segment">The text between two separators.</param>
    /// <returns>Whether it is a segment.</returns>
    private static bool IsSegment(string segment)
    {
        return segment.Length > 0
            && char.IsAsciiLetterOrDigit(segment[0])
            && segment.All(static character => char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '_');
    }
}
