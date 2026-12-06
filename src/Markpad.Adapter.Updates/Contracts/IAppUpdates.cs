namespace Markpad.Adapter.Updates.Contracts;

using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Finds a newer Markpad among the repository's GitHub releases, downloads it, and has it installed when Markpad quits
/// (PRD UPD-1 to UPD-4).
/// </summary>
public interface IAppUpdates
{
    /// <summary>
    /// Checks for a newer release and downloads it, so it is ready to install. Once one is ready, later calls report
    /// it without going online again. Two calls at once share one check.
    /// </summary>
    /// <param name="cancellationToken">Stops the check.</param>
    /// <returns>What the check found; it never throws, and a check that could not finish says so.</returns>
    Task<UpdateCheck> PrepareAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Has the update that is ready installed once Markpad's process ends, then Markpad started again if
    /// <paramref name="restart"/> says so. Called as Markpad quits; does nothing when no update is ready.
    /// </summary>
    /// <param name="restart">Whether to start Markpad again after installing.</param>
    void InstallAtExit(bool restart);
}
