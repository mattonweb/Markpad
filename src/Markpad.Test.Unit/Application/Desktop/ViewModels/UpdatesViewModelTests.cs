namespace Markpad.Test.Unit.Application.Desktop.ViewModels;

using System;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Updates.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="UpdatesViewModel"/> checks for updates, says what it found, and
/// restarts into one.
/// </summary>
[TestClass]
public sealed class UpdatesViewModelTests
{
    #region Public Methods

    /// <summary>
    /// Unit test to verify that with the setting off, Markpad never checks by itself.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task CheckQuietlyAsync_SettingOff_NeverChecks()
    {
        // Arrange (Given)
        FakeUpdates updates = new FakeUpdates(UpdateStatus.Ready, "2026.1210.1");
        UpdatesViewModel viewModel =
            Create(updates, checkForUpdates: false, new NoticeBarViewModel(_ => Task.FromResult(true)));

        // Act (When)
        await viewModel.CheckQuietlyAsync();

        // Assert (Then)
        Assert.AreEqual(
            0,
            updates.Checks,
            "With the setting off, Markpad should not check by itself.");
    }

    /// <summary>
    /// Unit test to verify that an update found by a check Markpad makes by itself shows with Restart to update.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task CheckQuietlyAsync_UpdateReady_OffersRestart()
    {
        // Arrange (Given)
        NoticeBarViewModel notice = new NoticeBarViewModel(_ => Task.FromResult(true));
        UpdatesViewModel viewModel = Create(new FakeUpdates(UpdateStatus.Ready, "2026.1210.1"), true, notice);

        // Act (When)
        await viewModel.CheckQuietlyAsync();

        // Assert (Then)
        Assert.IsTrue(
            notice.OffersRestart,
            "A ready update should offer Restart to update.");
        Assert.Contains(
            "2026.1210.1",
            notice.Message,
            "The notice should name the version that is ready.");
    }

    /// <summary>
    /// Unit test to verify that a check Markpad makes by itself says nothing when Markpad is up to date.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task CheckQuietlyAsync_UpToDate_SaysNothing()
    {
        // Arrange (Given)
        NoticeBarViewModel notice = new NoticeBarViewModel(_ => Task.FromResult(true));
        UpdatesViewModel viewModel = Create(new FakeUpdates(UpdateStatus.UpToDate, "2026.1205.1"), true, notice);

        // Act (When)
        await viewModel.CheckQuietlyAsync();

        // Assert (Then)
        Assert.IsFalse(
            notice.IsVisible,
            "A check Markpad makes by itself should be quiet when there is nothing new.");
    }

    /// <summary>
    /// Unit test to verify that Check for updates checks even with the setting off, and says Markpad is up to date.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Check_SettingOff_SaysLatestVersion()
    {
        // Arrange (Given)
        NoticeBarViewModel notice = new NoticeBarViewModel(_ => Task.FromResult(true));
        UpdatesViewModel viewModel = Create(new FakeUpdates(UpdateStatus.UpToDate, "2026.1205.1"), false, notice);

        // Act (When)
        await viewModel.CheckCommand.ExecuteAsync(null);

        // Assert (Then)
        Assert.AreEqual(
            "Markpad 2026.1205.1 is the latest version.",
            notice.Message,
            "A check the user asked for should say what it found, whatever the setting.");
        Assert.IsFalse(
            notice.OffersRestart,
            "With nothing new, the notice should not offer a restart.");
    }

    /// <summary>
    /// Unit test to verify that Restart to update quits Markpad and has it start again after installing.
    /// </summary>
    [TestMethod]
    public void Restart_Chosen_QuitsAndRestarts()
    {
        // Arrange (Given)
        ClosingWindow window = new ClosingWindow();
        UpdatesViewModel viewModel = new UpdatesViewModel(
            new FakeUpdates(UpdateStatus.Ready, "2026.1210.1"),
            new FakeSettings(checkForUpdates: true),
            new NoticeBarViewModel(_ => Task.FromResult(true)),
            window);

        // Act (When)
        viewModel.RestartCommand.Execute(null);

        // Assert (Then)
        Assert.IsTrue(
            window.HasQuit,
            "Restart to update should quit Markpad as closing its last window does.");
        Assert.IsTrue(
            viewModel.RestartsAfterQuit,
            "Markpad should start again once the update is installed.");
    }

    /// <summary>
    /// Unit test to verify that an update another window offered before it closed is offered again, even with the
    /// setting off, since the user's check found it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task OfferReadyAsync_SettingOff_OffersRestart()
    {
        // Arrange (Given)
        NoticeBarViewModel notice = new NoticeBarViewModel(_ => Task.FromResult(true));
        UpdatesViewModel viewModel = Create(new FakeUpdates(UpdateStatus.Ready, "2026.1210.1"), false, notice);

        // Act (When)
        await viewModel.OfferReadyAsync();

        // Assert (Then)
        Assert.IsTrue(
            notice.OffersRestart,
            "The ready update should offer Restart to update.");
        Assert.IsTrue(
            notice.HoldsUpdate,
            "The bar should hold the update until it is dismissed.");
    }

    /// <summary>
    /// Unit test to verify that an update found while another notice shows waits for it, then shows.
    /// </summary>
    [TestMethod]
    public void ShowUpdate_OtherNoticeShowing_ShowsAfterIt()
    {
        // Arrange (Given)
        NoticeBarViewModel notice = new NoticeBarViewModel(_ => Task.FromResult(true));
        notice.Show("The file changed on disk.");

        // Act (When)
        notice.ShowUpdate("Markpad 2026.1210.1 is ready.");
        string during = notice.Message;
        notice.Show(string.Empty);

        // Assert (Then)
        Assert.AreEqual(
            "The file changed on disk.",
            during,
            "The notice already showing should stay.");
        Assert.AreEqual(
            "Markpad 2026.1210.1 is ready.",
            notice.Message,
            "The update should show once the other notice goes.");
        Assert.IsTrue(
            notice.OffersRestart,
            "The update's notice should offer Restart to update.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Creates the view model with a window that is never used.
    /// </summary>
    /// <param name="updates">The updates.</param>
    /// <param name="checkForUpdates">The setting that allows checks Markpad makes by itself.</param>
    /// <param name="notice">The notice bar.</param>
    /// <returns>The view model.</returns>
    private static UpdatesViewModel Create(FakeUpdates updates, bool checkForUpdates, NoticeBarViewModel notice)
    {
        return new UpdatesViewModel(updates, new FakeSettings(checkForUpdates), notice, new ClosingWindow());
    }

    #endregion Private Methods

    #region Private Classes

    /// <summary>
    /// Updates that every check finds the same.
    /// </summary>
    private sealed class FakeUpdates : IAppUpdates
    {
        /// <summary>
        /// What every check finds.
        /// </summary>
        private readonly UpdateCheck _check;

        /// <summary>
        /// Initializes a new instance of the <see cref="FakeUpdates"/> class.
        /// </summary>
        /// <param name="status">What every check finds.</param>
        /// <param name="version">The version it names.</param>
        public FakeUpdates(UpdateStatus status, string version)
        {
            this._check = new UpdateCheck { Status = status, Version = new ReleaseVersion(version) };
        }

        /// <summary>
        /// Gets how many checks were made.
        /// </summary>
        public int Checks { get; private set; }

        /// <inheritdoc/>
        public Task<UpdateCheck> PrepareAsync(CancellationToken cancellationToken)
        {
            this.Checks++;
            return Task.FromResult(this._check);
        }

        /// <inheritdoc/>
        public void InstallAtExit(bool restart) => throw new NotSupportedException();
    }

    /// <summary>
    /// Settings that hold only the update setting asked for.
    /// </summary>
    private sealed class FakeSettings : ISettingsStore
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FakeSettings"/> class.
        /// </summary>
        /// <param name="checkForUpdates">The setting that allows checks Markpad makes by itself.</param>
        public FakeSettings(bool checkForUpdates)
        {
            SettingsViewModel editor = new SettingsViewModel(AppSettings.Default) { CheckForUpdates = checkForUpdates };
            this.Current = editor.Build() ?? AppSettings.Default;
        }

        /// <inheritdoc/>
        public event EventHandler? Changed
        {
            add
            {
                // These settings never change.
            }

            remove
            {
                // These settings never change.
            }
        }

        /// <inheritdoc/>
        public AppSettings Current { get; }

        /// <inheritdoc/>
        public SettingsLoad Load() => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<SettingsSaveStatus> SaveAsync(
            AppSettings settings,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    /// <summary>
    /// A window that records being closed and is asked nothing else.
    /// </summary>
    private sealed class ClosingWindow : IWindowServices
    {
        /// <summary>
        /// Gets a value indicating whether Markpad was told to quit.
        /// </summary>
        public bool HasQuit { get; private set; }

        /// <inheritdoc/>
        public Task<DocumentLocation?> PickDocumentAsync() => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<ExportTarget?> PickExportTargetAsync(string suggestedName, string? folder) =>
            throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<DocumentPath?> PickSaveTargetAsync(string suggestedName, string? folder) =>
            throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<DocumentPath?> PickPdfTargetAsync(string suggestedName, string? folder) =>
            throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<DocumentPath?> PickDiagramTargetAsync(string suggestedName, string? folder, DiagramFormat format) =>
            throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<DocumentPath?> PickImageAsync(string? folder) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<SaveChoice> AskSaveChangesAsync(string name) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<bool> ConfirmOpenAsync(string target) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<SettingsChoice> ShowSettingsAsync(SettingsViewModel editor) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<bool> LaunchAsync(Uri address) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<bool> LaunchAsync(FilePath path) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task<bool> OpenFolderAsync(string folder) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task CopyTextAsync(string text) => throw new NotSupportedException();

        /// <inheritdoc/>
        public Task CopyRichTextAsync(string html, string text) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Quit()
        {
            this.HasQuit = true;
        }
    }

    #endregion Private Classes
}
