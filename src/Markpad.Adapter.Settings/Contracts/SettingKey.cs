namespace Markpad.Adapter.Settings.Contracts;

using System;

/// <summary>
/// The name of a key in <c>settings.json</c>, as the file spells it, such as <c>openMode</c>.
/// </summary>
public readonly record struct SettingKey
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SettingKey"/> class.
    /// </summary>
    /// <param name="value">The key's name.</param>
    /// <exception cref="ArgumentNullException">The name is <see langword="null"/>.</exception>
    public SettingKey(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        this.Value = value;
    }

    /// <summary>
    /// Gets the key's name.
    /// </summary>
    public string Value { get; }
}
