namespace Markpad.Adapter.Shell.Services;

using Markpad.Adapter.Shell.Entities;

/// <summary>
/// Writes and deletes string values under <c>HKEY_CURRENT_USER</c>, behind an interface so tests never touch the
/// registry.
/// </summary>
internal interface ICurrentUserRegistry
{
    /// <summary>
    /// Writes a string value, creating its key.
    /// </summary>
    /// <param name="entry">The key, the value's name, and its data.</param>
    void Write(RegistryEntry entry);

    /// <summary>
    /// Deletes a value, leaving its key and the key's other values. A value or key that is not there is left as it is.
    /// </summary>
    /// <param name="entry">The key and the value's name; the data is not read.</param>
    void Delete(RegistryEntry entry);

    /// <summary>
    /// Deletes a key with everything under it. A key that is not there is left as it is.
    /// </summary>
    /// <param name="key">The key's path under <c>HKEY_CURRENT_USER</c>.</param>
    void DeleteKey(string key);
}
