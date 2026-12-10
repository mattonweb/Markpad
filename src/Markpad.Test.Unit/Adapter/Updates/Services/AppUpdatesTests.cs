namespace Markpad.Test.Unit.Adapter.Updates.Services;

using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Updates.Contracts;
using Markpad.Adapter.Updates.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="AppUpdates"/> checks for, reports and installs updates, through a
/// fake feed that never goes online.
/// </summary>
[TestClass]
public sealed class AppUpdatesTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that a copy the installer did not install reports so, and never looks online.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PrepareAsync_NotInstalled_ReportsNotInstalled()
    {
        // Arrange (Given)
        FakeFeed feed = new FakeFeed { IsInstalled = false };
        AppUpdates updates = new AppUpdates(feed, NullLogger<AppUpdates>.Instance);

        // Act (When)
        UpdateCheck check = await updates.PrepareAsync(CancellationToken.None);

        // Assert (Then)
        Assert.AreEqual(
            UpdateStatus.NotInstalled,
            check.Status,
            "A copy that was not installed should say so.");
        Assert.AreEqual(
            0,
            feed.Downloads,
            "A copy that was not installed should never look for a release.");
    }

    /// <summary>
    /// Unit test to verify that with no newer release, the check reports the running version as the latest.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PrepareAsync_NoNewerRelease_ReportsUpToDate()
    {
        // Arrange (Given)
        FakeFeed feed = new FakeFeed { CurrentVersion = new ReleaseVersion("2026.1205.1") };
        AppUpdates updates = new AppUpdates(feed, NullLogger<AppUpdates>.Instance);

        // Act (When)
        UpdateCheck check = await updates.PrepareAsync(CancellationToken.None);

        // Assert (Then)
        Assert.AreEqual(
            UpdateStatus.UpToDate,
            check.Status,
            "With no newer release, Markpad should be up to date.");
        Assert.AreEqual(
            new ReleaseVersion("2026.1205.1"),
            check.Version,
            "The check should name the running version.");
    }

    /// <summary>
    /// Unit test to verify that a newer release is downloaded and reported ready, and that later checks report it
    /// without looking again.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PrepareAsync_NewerRelease_ReportsReadyOnce()
    {
        // Arrange (Given)
        FakeFeed feed = new FakeFeed { Newer = new ReleaseVersion("2026.1210.1") };
        AppUpdates updates = new AppUpdates(feed, NullLogger<AppUpdates>.Instance);
        _ = await updates.PrepareAsync(CancellationToken.None);

        // Act (When)
        UpdateCheck check = await updates.PrepareAsync(CancellationToken.None);

        // Assert (Then)
        Assert.AreEqual(
            UpdateStatus.Ready,
            check.Status,
            "A downloaded release should be ready to install.");
        Assert.AreEqual(
            new ReleaseVersion("2026.1210.1"),
            check.Version,
            "The check should name the release that is ready.");
        Assert.AreEqual(
            1,
            feed.Downloads,
            "Once a release is ready, a later check should not look again.");
    }

    /// <summary>
    /// Unit test to verify that a check that throws reports a failure instead, and that the next check tries again.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task PrepareAsync_FeedThrows_ReportsFailedAndTriesAgain()
    {
        // Arrange (Given)
        FakeFeed feed = new FakeFeed { Failure = new HttpRequestException("No connection.") };
        AppUpdates updates = new AppUpdates(feed, NullLogger<AppUpdates>.Instance);

        // Act (When)
        UpdateCheck first = await updates.PrepareAsync(CancellationToken.None);
        _ = await updates.PrepareAsync(CancellationToken.None);

        // Assert (Then)
        Assert.AreEqual(
            UpdateStatus.Failed,
            first.Status,
            "A check that could not reach GitHub should report a failure, not throw.");
        Assert.AreEqual(
            2,
            feed.Downloads,
            "A failed check should be tried again the next time.");
    }

    /// <summary>
    /// Unit test to verify that quitting with an update ready starts the installer, restarting Markpad when asked.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task InstallAtExit_UpdateReady_StartsInstaller()
    {
        // Arrange (Given)
        FakeFeed feed = new FakeFeed { Newer = new ReleaseVersion("2026.1210.1") };
        AppUpdates updates = new AppUpdates(feed, NullLogger<AppUpdates>.Instance);
        _ = await updates.PrepareAsync(CancellationToken.None);

        // Act (When)
        updates.InstallAtExit(restart: true);

        // Assert (Then)
        Assert.AreEqual(
            true,
            feed.Installed,
            "Quitting with an update ready should install it, restarting Markpad as asked.");
    }

    /// <summary>
    /// Unit test to verify that quitting with no update ready starts nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task InstallAtExit_UpToDate_StartsNothing()
    {
        // Arrange (Given)
        FakeFeed feed = new FakeFeed();
        AppUpdates updates = new AppUpdates(feed, NullLogger<AppUpdates>.Instance);
        _ = await updates.PrepareAsync(CancellationToken.None);

        // Act (When)
        updates.InstallAtExit(restart: false);

        // Assert (Then)
        Assert.IsNull(
            feed.Installed,
            "With nothing downloaded, quitting should not start the installer.");
    }

    #endregion Public Methods

    #region Private Classes

    /// <summary>
    /// A feed that answers from its properties and records what it was asked.
    /// </summary>
    private sealed class FakeFeed : IUpdateFeed
    {
        /// <inheritdoc/>
        public bool IsInstalled { get; init; } = true;

        /// <inheritdoc/>
        public ReleaseVersion? CurrentVersion { get; init; }

        /// <summary>
        /// Gets the newer release the feed downloads, or <see langword="null"/> for none.
        /// </summary>
        public ReleaseVersion? Newer { get; init; }

        /// <summary>
        /// Gets what the feed throws when asked for a release, or <see langword="null"/> to answer.
        /// </summary>
        public Exception? Failure { get; init; }

        /// <summary>
        /// Gets how many times the feed was asked for a newer release.
        /// </summary>
        public int Downloads { get; private set; }

        /// <summary>
        /// Gets the restart the installer was started with, or <see langword="null"/> when it was not started.
        /// </summary>
        public bool? Installed { get; private set; }

        /// <inheritdoc/>
        public Task<ReleaseVersion?> DownloadNewerAsync(CancellationToken cancellationToken)
        {
            this.Downloads++;
            return this.Failure is null
                ? Task.FromResult(this.Newer)
                : Task.FromException<ReleaseVersion?>(this.Failure);
        }

        /// <inheritdoc/>
        public void InstallAtExit(bool restart)
        {
            this.Installed = restart;
        }
    }

    #endregion Private Classes
}
