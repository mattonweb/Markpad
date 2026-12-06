namespace Markpad.Adapter.Shell.Contracts;

using System;
using System.Linq;

/// <summary>
/// The name the running instance's lock and pipe are made from: letters, digits, periods, hyphens and underscores.
/// </summary>
public readonly record struct InstanceName
{
    /// <summary>
    /// The longest name accepted.
    /// </summary>
    private const int MostCharacters = 100;

    /// <summary>
    /// Initializes a new instance of the <see cref="InstanceName"/> class.
    /// </summary>
    /// <param name="value">The name.</param>
    /// <exception cref="ArgumentException">The name is empty, too long, or holds another character.</exception>
    public InstanceName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value.Length > MostCharacters || !value.All(IsNameCharacter))
        {
            throw new ArgumentException("The name may hold only letters, digits, '.', '-' and '_'.", nameof(value));
        }

        this.Value = value;
    }

    /// <summary>
    /// Gets the name.
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// Gets whether a character may appear in a name.
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> for an ASCII letter or digit, a period, a hyphen or an underscore.</returns>
    private static bool IsNameCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '_';
    }
}
