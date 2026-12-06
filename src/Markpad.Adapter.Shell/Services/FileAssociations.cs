namespace Markpad.Adapter.Shell.Services;

using System;
using System.IO;
using System.Security;
using Markpad.Adapter.Shell.Configuration;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Adapter.Shell.Entities;

/// <summary>
/// Registers Markpad as a handler for its file types under <c>HKEY_CURRENT_USER</c>, or removes it, then tells
/// Explorer.
/// </summary>
internal sealed class FileAssociations : IFileAssociations
{
    /// <summary>
    /// Windows' Default apps page, opened at Markpad's entry (PRD OPEN-3).
    /// </summary>
    private static readonly Uri DefaultApps =
        new Uri("ms-settings:defaultapps?registeredAppUser=" + ShellRegistration.ApplicationName);

    #region Private Fields

    /// <summary>
    /// Writes the values.
    /// </summary>
    private readonly ICurrentUserRegistry _registry;

    /// <summary>
    /// Tells Explorer.
    /// </summary>
    private readonly INativeShell _shell;

    /// <summary>
    /// Names the program.
    /// </summary>
    private readonly ShellOptions _options;

    #endregion

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="FileAssociations"/> class.
    /// </summary>
    /// <param name="registry">Writes the values.</param>
    /// <param name="shell">Tells Explorer.</param>
    /// <param name="options">Names the program.</param>
    public FileAssociations(ICurrentUserRegistry registry, INativeShell shell, ShellOptions options)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(options);
        this._registry = registry;
        this._shell = shell;
        this._options = options;
    }

    #endregion

    #region Properties

    /// <inheritdoc/>
    public Uri DefaultAppsPage => DefaultApps;

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public bool Register()
    {
        try
        {
            foreach (RegistryEntry entry in ShellRegistration.EntriesFor(this._options.Executable))
            {
                this._registry.Write(entry);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return false;
        }

        this._shell.NotifyAssociationsChanged();
        return true;
    }

    /// <inheritdoc/>
    public bool Unregister()
    {
        try
        {
            foreach (RegistryEntry entry in ShellRegistration.SharedEntriesFor(this._options.Executable))
            {
                this._registry.Delete(entry);
            }

            foreach (string key in ShellRegistration.OwnedKeys())
            {
                this._registry.DeleteKey(key);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return false;
        }

        this._shell.NotifyAssociationsChanged();
        return true;
    }

    #endregion
}
