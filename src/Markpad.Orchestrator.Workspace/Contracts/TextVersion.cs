namespace Markpad.Orchestrator.Workspace.Contracts;

using System;

/// <summary>
/// The version of a tab's text: it goes up by one with every change, so a change the page made against an older
/// version is recognized and refused (docs/SDD.md section 5.3).
/// </summary>
public readonly record struct TextVersion
{
    /// <summary>
    /// The version of text as first loaded.
    /// </summary>
    public static readonly TextVersion First = new TextVersion(0);

    /// <summary>
    /// Initializes a new instance of the <see cref="TextVersion"/> class.
    /// </summary>
    /// <param name="value">The version, zero or more.</param>
    public TextVersion(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the version.
    /// </summary>
    public int Value { get; }

    /// <summary>
    /// Gets the version after this one.
    /// </summary>
    /// <returns>The next version.</returns>
    public TextVersion Next()
    {
        return new TextVersion(this.Value + 1);
    }
}
