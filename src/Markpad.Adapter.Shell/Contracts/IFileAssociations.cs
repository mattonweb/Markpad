namespace Markpad.Adapter.Shell.Contracts;

using System;

/// <summary>
/// Registers Markpad with Windows for the current user, with no administrator rights (PRD OPEN-2, OPEN-3,
/// docs/SDD.md section 6): in "Open with" for <c>.md</c>, <c>.markdown</c>, <c>.mdown</c>, <c>.mkd</c>, <c>.txt</c>,
/// <c>.log</c>, <c>.yml</c>, <c>.yaml</c> and <c>.toml</c>, and in Default apps for Markdown. Windows protects the
/// user's default choice, so Markpad never writes it.
/// </summary>
public interface IFileAssociations
{
    /// <summary>
    /// Gets the address of Windows' Default apps page for Markpad, where the user chooses it as the default.
    /// </summary>
    Uri DefaultAppsPage { get; }

    /// <summary>
    /// Writes the registration under <c>HKEY_CURRENT_USER</c>, then tells Explorer. Running it again rewrites the
    /// same values, so it also points the registration at a moved program.
    /// </summary>
    /// <returns><see langword="true"/> when every value was written.</returns>
    bool Register();

    /// <summary>
    /// Deletes the registration, as uninstalling does: Markpad's own keys, and its values in keys other programs share,
    /// leaving theirs. Then tells Explorer. Running it when Markpad is not registered changes nothing.
    /// </summary>
    /// <returns><see langword="true"/> when nothing of the registration is left.</returns>
    bool Unregister();
}
