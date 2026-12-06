namespace Markpad.Adapter.Shell.Contracts;

/// <summary>
/// Asks Windows to start Markpad again after a Windows update or restart, with no arguments, so it restores its
/// session (PRD SESS-9). Windows does so only for users who turned on restarting their apps, and only for a process
/// that has run for at least a minute. A crash or a hang never restarts it.
/// </summary>
public interface IApplicationRestart
{
    /// <summary>
    /// Registers this process for restart.
    /// </summary>
    /// <returns><see langword="true"/> when Windows accepted the registration.</returns>
    bool Register();
}
