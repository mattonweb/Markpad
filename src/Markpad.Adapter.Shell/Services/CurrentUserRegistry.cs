namespace Markpad.Adapter.Shell.Services;

using System;
using Markpad.Adapter.Shell.Entities;
using Microsoft.Win32;

/// <summary>
/// Writes string values under <c>HKEY_CURRENT_USER</c>, which needs no administrator rights.
/// </summary>
internal sealed class CurrentUserRegistry : ICurrentUserRegistry
{
    /// <inheritdoc/>
    public void Write(RegistryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(entry.Key, writable: true))
        {
            key.SetValue(entry.Name, entry.Data, RegistryValueKind.String);
        }
    }
}
