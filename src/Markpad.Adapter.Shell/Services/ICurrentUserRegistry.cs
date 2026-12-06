namespace Markpad.Adapter.Shell.Services;

using Markpad.Adapter.Shell.Entities;

/// <summary>
/// Writes string values under <c>HKEY_CURRENT_USER</c>, behind an interface so tests never touch the registry.
/// </summary>
internal interface ICurrentUserRegistry
{
    /// <summary>
    /// Writes a string value, creating its key.
    /// </summary>
    /// <param name="entry">The key, the value's name, and its data.</param>
    void Write(RegistryEntry entry);
}
