namespace Markpad.Test.Integration.Adapter.Shell;

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Shell;
using Markpad.Adapter.Shell.Configuration;
using Markpad.Adapter.Shell.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains integration tests for verifying the single-instance channel over a real mutex and a real named pipe: one
/// claim at a time, and a later start's files reaching the instance (PRD OPEN-4, OPEN-6). Each test has an instance
/// name of its own, so it never meets a running Markpad or another test.
/// </summary>
[TestClass]
[SupportedOSPlatform("windows")]
public sealed class InstanceChannelTests
{
    /// <summary>
    /// How long a test waits for a request to arrive.
    /// </summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The services of the instance that claims.
    /// </summary>
    private ServiceProvider? _first;

    /// <summary>
    /// The services of a later start.
    /// </summary>
    private ServiceProvider? _second;

    #region Public Methods

    /// <summary>
    /// Registers two starts under a new instance name before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        ShellOptions options = new ShellOptions
        {
            InstanceName = new InstanceName("MarkpadTest-" + Guid.NewGuid().ToString("N")),
            Executable = new ExecutablePath(@"C:\Users\gardener\AppData\Local\Programs\Markpad\Markpad.exe"),
        };
        this._first = CreateProvider(options);
        this._second = CreateProvider(options);
    }

    /// <summary>
    /// Disposes both starts after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._second?.Dispose();
        this._first?.Dispose();
    }

    /// <summary>
    /// Unit test to verify that once one process has claimed the instance, another cannot. The second claim runs on
    /// a thread of its own, since a mutex lets the thread that owns it claim it again.
    /// </summary>
    [TestMethod]
    public void TryClaim_Claimed_FailsElsewhere()
    {
        // Arrange (Given)
        IInstanceChannel first = this._first!.GetRequiredService<IInstanceChannel>();
        IInstanceChannel second = this._second!.GetRequiredService<IInstanceChannel>();
        bool claimedFirst = first.TryClaim();
        bool claimedSecond = true;

        // Act (When)
        Thread later = new Thread(() => claimedSecond = second.TryClaim());
        later.Start();
        later.Join();

        // Assert (Then)
        Assert.IsTrue(
            claimedFirst,
            "The first start should claim the instance.");
        Assert.IsFalse(
            claimedSecond,
            "A later start should find the instance claimed.");
    }

    /// <summary>
    /// Unit test to verify that a later start's files reach the instance that listens, in order.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task Send_Listening_RaisesRequested()
    {
        // Arrange (Given)
        IInstanceChannel first = this._first!.GetRequiredService<IInstanceChannel>();
        IInstanceChannel second = this._second!.GetRequiredService<IInstanceChannel>();
        TaskCompletionSource<ImmutableArray<RequestedPath>> received =
            new TaskCompletionSource<ImmutableArray<RequestedPath>>(TaskCreationOptions.RunContinuationsAsynchronously);
        first.Requested += (_, e) => received.TrySetResult(e.Paths);
        first.TryClaim();
        first.Listen();
        RequestedPath[] paths =
        [
            new RequestedPath(@"C:\garden\notes\plan.md"),
            new RequestedPath(@"C:\garden\notes\seeds.md"),
        ];

        // Act (When)
        bool sent = await Task.Run(() => second.Send([.. paths]));
        ImmutableArray<RequestedPath> request = await received.Task.WaitAsync(Patience);

        // Assert (Then)
        Assert.IsTrue(
            sent,
            "The later start should reach the instance.");
        CollectionAssert.AreEqual(
            paths,
            request.ToArray(),
            "The instance should receive the files in order.");
    }

    /// <summary>
    /// Unit test to verify that a start that finds no instance listening is told so, after the connect timeout, and
    /// can start on its own.
    /// </summary>
    [TestMethod]
    public void Send_NothingListening_Fails()
    {
        // Arrange (Given)
        IInstanceChannel second = this._second!.GetRequiredService<IInstanceChannel>();

        // Act (When)
        bool sent = second.Send([new RequestedPath(@"C:\garden\notes\plan.md")]);

        // Assert (Then)
        Assert.IsFalse(
            sent,
            "With nothing listening, sending should fail.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Registers the shell adapter for one start.
    /// </summary>
    /// <param name="options">The instance's name and the program's path.</param>
    /// <returns>The services. The caller disposes them.</returns>
    private static ServiceProvider CreateProvider(ShellOptions options)
    {
        ServiceCollection services = new ServiceCollection();
        services.AddShellAdapter(options);
        return services.BuildServiceProvider();
    }

    #endregion Private Methods
}
