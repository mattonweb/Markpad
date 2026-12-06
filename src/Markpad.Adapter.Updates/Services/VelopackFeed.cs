namespace Markpad.Adapter.Updates.Services;

using System;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Updates.Configuration;
using Markpad.Adapter.Updates.Contracts;
using Velopack;
using Velopack.Sources;

/// <summary>
/// Velopack's update manager, reading the full releases of the repository the options name. It is created on first
/// use, so a start that never checks for updates never builds it.
/// </summary>
internal sealed class VelopackFeed : IUpdateFeed
{
    /// <summary>
    /// Velopack's update manager.
    /// </summary>
    private readonly Lazy<UpdateManager> _manager;

    /// <summary>
    /// The release downloaded and waiting to be installed, or <see langword="null"/> before one is.
    /// </summary>
    private VelopackAsset? _downloaded;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="VelopackFeed"/> class.
    /// </summary>
    /// <param name="options">The repository that holds the releases.</param>
    public VelopackFeed(UpdatesOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        string repository = options.Repository.AbsoluteUri.TrimEnd('/');
        this._manager = new Lazy<UpdateManager>(
            () => new UpdateManager(new GithubSource(repository, accessToken: null, prerelease: false)));
    }

    #endregion Constructors

    #region Properties

    /// <inheritdoc/>
    public bool IsInstalled => this._manager.Value.IsInstalled;

    /// <inheritdoc/>
    public ReleaseVersion? CurrentVersion
    {
        get
        {
            UpdateManager manager = this._manager.Value;
            string? current = manager.IsInstalled ? manager.CurrentVersion?.ToString() : null;
            return current is null ? null : new ReleaseVersion(current);
        }
    }

    #endregion Properties

    #region Public Methods

    /// <inheritdoc/>
    public async Task<ReleaseVersion?> DownloadNewerAsync(CancellationToken cancellationToken)
    {
        UpdateManager manager = this._manager.Value;
        UpdateInfo? update = await manager.CheckForUpdatesAsync().ConfigureAwait(false);
        if (update is null)
        {
            return null;
        }

        await manager.DownloadUpdatesAsync(update, progress: null, cancellationToken).ConfigureAwait(false);
        VelopackAsset release = update.TargetFullRelease;
        this._downloaded = release;
        return new ReleaseVersion(release.Version.ToString());
    }

    /// <inheritdoc/>
    public void InstallAtExit(bool restart)
    {
        if (this._downloaded is null)
        {
            return;
        }

        this._manager.Value.WaitExitThenApplyUpdates(this._downloaded, silent: true, restart, restartArgs: []);
    }

    #endregion Public Methods
}
