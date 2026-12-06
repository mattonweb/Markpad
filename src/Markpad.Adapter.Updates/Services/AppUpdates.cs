namespace Markpad.Adapter.Updates.Services;

using System;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Updates.Contracts;

/// <summary>
/// Checks for updates and has one installed at exit (PRD UPD-1 to UPD-4). A check that cannot finish never stops
/// Markpad: it reports <see cref="UpdateStatus.Failed"/>, and the next check tries again. Called from one thread at a
/// time, the window's.
/// </summary>
internal sealed class AppUpdates : IAppUpdates
{
    /// <summary>
    /// Velopack, reading the GitHub releases.
    /// </summary>
    private readonly IUpdateFeed _feed;

    /// <summary>
    /// The latest check: running, finished, or <see langword="null"/> before the first.
    /// </summary>
    private Task<UpdateCheck>? _latest;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="AppUpdates"/> class.
    /// </summary>
    /// <param name="feed">Velopack, reading the GitHub releases.</param>
    public AppUpdates(IUpdateFeed feed)
    {
        ArgumentNullException.ThrowIfNull(feed);
        this._feed = feed;
    }

    #endregion Constructors

    #region Public Methods

    /// <inheritdoc/>
    public Task<UpdateCheck> PrepareAsync(CancellationToken cancellationToken)
    {
        Task<UpdateCheck>? latest = this._latest;
        if (latest is not null && (!latest.IsCompleted || IsReady(latest)))
        {
            return latest;
        }

        this._latest = this.CheckAsync(cancellationToken);
        return this._latest;
    }

    /// <inheritdoc/>
    public void InstallAtExit(bool restart)
    {
        Task<UpdateCheck>? latest = this._latest;
        if (latest is null || !IsReady(latest))
        {
            return;
        }

#pragma warning disable CA1031 // Boundary: Markpad is quitting; a failed install keeps this version installed.
        try
        {
            this._feed.InstallAtExit(restart);
        }
        catch (Exception)
        {
            // Nothing to tell: the window has closed, and this version stays installed.
        }
#pragma warning restore CA1031
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets whether a finished check left an update ready to install.
    /// </summary>
    /// <param name="check">The check.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    private static bool IsReady(Task<UpdateCheck> check)
    {
        return check.IsCompletedSuccessfully && check.Result.Status == UpdateStatus.Ready;
    }

    /// <summary>
    /// Checks for a newer release and downloads it.
    /// </summary>
    /// <param name="cancellationToken">Stops the check.</param>
    /// <returns>What the check found.</returns>
    private async Task<UpdateCheck> CheckAsync(CancellationToken cancellationToken)
    {
#pragma warning disable CA1031 // Boundary: a scheduled update check must never stop Markpad; the result says it failed.
        try
        {
            if (!this._feed.IsInstalled)
            {
                return new UpdateCheck { Status = UpdateStatus.NotInstalled };
            }

            ReleaseVersion? newer = await this._feed.DownloadNewerAsync(cancellationToken).ConfigureAwait(false);
            return newer is null
                ? new UpdateCheck { Status = UpdateStatus.UpToDate, Version = this._feed.CurrentVersion }
                : new UpdateCheck { Status = UpdateStatus.Ready, Version = newer };
        }
        catch (Exception)
        {
            return new UpdateCheck { Status = UpdateStatus.Failed };
        }
#pragma warning restore CA1031
    }

    #endregion Private Methods
}
