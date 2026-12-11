namespace Markpad.Adapter.Shell.Contracts;

using System;

/// <summary>
/// The fully qualified path of a file chosen in a dialog.
/// </summary>
public readonly record struct ChosenFile
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ChosenFile"/> class.
    /// </summary>
    /// <param name="value">The path.</param>
    /// <exception cref="ArgumentException">The path is empty.</exception>
    public ChosenFile(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the path.
    /// </summary>
    public string Value { get; }
}
