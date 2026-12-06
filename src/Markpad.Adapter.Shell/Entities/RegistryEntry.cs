namespace Markpad.Adapter.Shell.Entities;

/// <summary>
/// One string value under <c>HKEY_CURRENT_USER</c>.
/// </summary>
internal sealed record RegistryEntry
{
    /// <summary>
    /// Gets the key's path under <c>HKEY_CURRENT_USER</c>, such as <c>Software\Classes\.md\OpenWithProgids</c>.
    /// </summary>
    required public string Key { get; init; }

    /// <summary>
    /// Gets the value's name; empty for the key's default value.
    /// </summary>
    required public string Name { get; init; }

    /// <summary>
    /// Gets the value's data.
    /// </summary>
    required public string Data { get; init; }
}
