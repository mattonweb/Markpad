namespace Markpad.Adapter.Updates.Contracts;

/// <summary>
/// What a check for updates found.
/// </summary>
public enum UpdateStatus
{
    /// <summary>
    /// This copy was not installed by Markpad's installer, so it cannot update itself: it was built from source or run
    /// from the portable zip.
    /// </summary>
    NotInstalled,

    /// <summary>
    /// No release is newer than this one.
    /// </summary>
    UpToDate,

    /// <summary>
    /// A newer release is downloaded and installs when Markpad quits.
    /// </summary>
    Ready,

    /// <summary>
    /// The check or the download did not finish, for instance with no connection.
    /// </summary>
    Failed,
}
