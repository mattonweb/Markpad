namespace Markpad.Adapter.Shell.Services;

/// <summary>
/// The Windows calls the adapter's services make, behind an interface so tests can run them without touching
/// Windows.
/// </summary>
internal interface INativeShell
{
    /// <summary>
    /// Tells Explorer that file associations changed.
    /// </summary>
    void NotifyAssociationsChanged();

    /// <summary>
    /// Lets the running instance bring its window to the front.
    /// </summary>
    void AllowForeground();

    /// <summary>
    /// Registers this process for restart after a Windows update or restart.
    /// </summary>
    /// <returns><see langword="true"/> when Windows accepted it.</returns>
    bool RegisterRestart();
}
