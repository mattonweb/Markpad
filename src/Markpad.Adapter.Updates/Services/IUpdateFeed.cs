namespace Markpad.Adapter.Updates.Services;

using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Updates.Contracts;

/// <summary>
/// Velopack's update manager, reading the repository's GitHub releases, behind an interface so tests never go online
/// or start Velopack's updater.
/// </summary>
internal interface IUpdateFeed
{
    /// <summary>
    /// Gets a value indicating whether Markpad's installer installed this copy, which is the only kind that updates.
    /// </summary>
    bool IsInstalled { get; }

    /// <summary>
    /// Gets the running version, or <see langword="null"/> when this copy was not installed.
    /// </summary>
    ReleaseVersion? CurrentVersion { get; }

    /// <summary>
    /// Finds the newest release and downloads it when it is newer than this one.
    /// </summary>
    /// <param name="cancellationToken">Stops the download.</param>
    /// <returns>The downloaded release's version, or <see langword="null"/> when there is none newer.</returns>
    Task<ReleaseVersion?> DownloadNewerAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Starts Velopack's updater, which waits for Markpad's process to end, installs the downloaded release without
    /// showing anything, and starts Markpad again if asked.
    /// </summary>
    /// <param name="restart">Whether to start Markpad again after installing.</param>
    void InstallAtExit(bool restart);
}
