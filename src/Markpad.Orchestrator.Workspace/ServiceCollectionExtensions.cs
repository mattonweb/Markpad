namespace Markpad.Orchestrator.Workspace;

using System;
using Markpad.Orchestrator.Workspace.Configuration;
using Markpad.Orchestrator.Workspace.Contracts;
using Markpad.Orchestrator.Workspace.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// Registers the workspace orchestrator. The caller registers the documents, settings and Markdown adapters it works
/// across; the Markdown adapter says where a vault keeps its attachments.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IWorkspace"/>, <see cref="IRecentFiles"/>, <see cref="IAttachments"/>,
    /// <see cref="INoteReader"/> and the services behind them.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="options">The workspace's options.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddWorkspaceOrchestrator(
        this IServiceCollection services,
        WorkspaceOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(options);
        services.AddSingleton<SessionBook>();
        services.AddSingleton<DiskWatches>();
        services.AddSingleton<SessionWriter>();
        services.AddSingleton<RecentFiles>();
        services.AddSingleton<IRecentFiles>(provider => provider.GetRequiredService<RecentFiles>());
        services.AddSingleton<IWorkspace, Workspace>();
        services.AddSingleton<IAttachments, Attachments>();
        services.AddSingleton<INoteReader, NoteReader>();
        return services;
    }
}
