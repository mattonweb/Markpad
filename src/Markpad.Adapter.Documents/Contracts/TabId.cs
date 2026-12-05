namespace Markpad.Adapter.Documents.Contracts;

using System;

/// <summary>
/// Identifies a tab for as long as it exists, across restarts: the session store names its text file after it, and
/// every message between the window and the document page carries it (docs/SDD.md sections 4.3 and 5.6).
/// </summary>
public readonly record struct TabId
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TabId"/> class.
    /// </summary>
    /// <param name="value">The identifier, which must not be empty.</param>
    public TabId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("A tab identifier is never empty.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the identifier.
    /// </summary>
    public Guid Value { get; }

    /// <summary>
    /// Writes the identifier as 32 lowercase hexadecimal digits, the form file names and messages use.
    /// </summary>
    /// <returns>The identifier as text.</returns>
    public override string ToString()
    {
        return this.Value.ToString("N");
    }
}
