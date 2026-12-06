namespace Markpad.Adapter.Shell.Services;

using System;
using Markpad.Adapter.Shell.Contracts;

/// <summary>
/// Registers Markpad with Windows' application restart service (PRD SESS-9).
/// </summary>
internal sealed class ApplicationRestart : IApplicationRestart
{
    /// <summary>
    /// Makes the Windows call.
    /// </summary>
    private readonly INativeShell _shell;

    #region Public Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="ApplicationRestart"/> class.
    /// </summary>
    /// <param name="shell">Makes the Windows call.</param>
    public ApplicationRestart(INativeShell shell)
    {
        ArgumentNullException.ThrowIfNull(shell);
        this._shell = shell;
    }

    #endregion

    #region Public Methods

    /// <inheritdoc/>
    public bool Register()
    {
        return this._shell.RegisterRestart();
    }

    #endregion
}
