namespace Markpad.Test.Unit.Orchestrator.Workspace;

using System;
using System.IO.Abstractions;
using Markpad.Adapter.Documents;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown;
using Markpad.Adapter.Settings;
using Markpad.Orchestrator.Workspace;
using Markpad.Orchestrator.Workspace.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

/// <summary>
/// Builds the workspace the way the application registers it, over the real documents adapter on a fake file system,
/// a fake clock and a watcher the tests drive.
/// </summary>
internal static class WorkspaceTestHost
{
    #region Public Methods

    /// <summary>
    /// Registers the adapter and the workspace and builds the service provider. The caller disposes it.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    /// <param name="clock">The clock.</param>
    /// <param name="watcher">The watcher.</param>
    /// <param name="restoreSession">Whether the session store is written and read.</param>
    /// <returns>The service provider.</returns>
    public static ServiceProvider CreateProvider(
        IFileSystem fileSystem,
        FakeTimeProvider clock,
        FakeDocumentWatcher watcher,
        bool restoreSession = true)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton(fileSystem);
        services.AddSingleton<TimeProvider>(clock);
        services.AddDocumentsAdapter(DocumentsAdapterTestHost.Options);
        services.AddSettingsAdapter(SettingsTestHost.Options);
        services.AddMarkdownAdapter();
        services.AddSingleton<IDocumentWatcher>(watcher);
        services.AddWorkspaceOrchestrator(new WorkspaceOptions { RestoreSession = restoreSession });
        return services.BuildServiceProvider();
    }

    #endregion Public Methods
}
