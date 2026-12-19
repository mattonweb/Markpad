namespace Markpad.Test.Unit.Application.Desktop.Services;

using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Application.Desktop.Services;
using Markpad.Orchestrator.Workspace.Contracts;
using Markpad.Test.Unit.Orchestrator.Workspace;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying the behavior of the <see cref="WindowWorkspace"/> class, over the real workspace.
/// </summary>
[TestClass]
public sealed class WindowWorkspaceTests
{
    /// <summary>
    /// The services, with the workspace every window shares.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// Registers the workspace over an empty fake file system before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._provider = WorkspaceTestHost.CreateProvider(
            new MockFileSystem(),
            new FakeTimeProvider(),
            new FakeDocumentWatcher());
    }

    /// <summary>
    /// Disposes the services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    #region Public Methods

    /// <summary>
    /// Unit test to verify that a window's tab order goes to the window set, which knows every window's tabs, rather
    /// than to the workspace.
    /// </summary>
    [TestMethod]
    public void Arrange_WindowsOrder_HandsItToTheWindowSet()
    {
        // Arrange (Given)
        int arrangements = 0;
        WindowWorkspace window = new WindowWorkspace(this.Shared(), () => arrangements++);
        TabSnapshot tab = window.CreateUntitled(TabMode.LivePreview);

        // Act (When)
        window.Arrange([tab.Id], tab.Id);

        // Assert (Then)
        Assert.AreEqual(
            1,
            arrangements,
            "The window set should be asked to arrange every window's tabs.");
    }

    /// <summary>
    /// Unit test to verify that a tab one window opens is in the workspace every window shares.
    /// </summary>
    [TestMethod]
    public void CreateUntitled_InOneWindow_OpensInSharedWorkspace()
    {
        // Arrange (Given)
        IWorkspace shared = this.Shared();
        WindowWorkspace window = new WindowWorkspace(shared, () => { });

        // Act (When)
        TabSnapshot tab = window.CreateUntitled(TabMode.PlainText);

        // Assert (Then)
        Assert.IsTrue(
            shared.Tabs.Any(snapshot => snapshot.Id == tab.Id),
            "The shared workspace should hold the window's tab.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets the workspace every window shares.
    /// </summary>
    /// <returns>The workspace.</returns>
    private IWorkspace Shared()
    {
        return this._provider!.GetRequiredService<IWorkspace>();
    }

    #endregion Private Methods
}
