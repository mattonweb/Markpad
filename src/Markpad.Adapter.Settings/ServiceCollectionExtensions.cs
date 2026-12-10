namespace Markpad.Adapter.Settings;

using System;
using System.IO.Abstractions;
using Markpad.Adapter.Settings.Configuration;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Settings.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// Registers the settings adapter with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IAppStateStore"/> and <see cref="ISettingsStore"/> as singletons. The adapter uses the
    /// registered <c>System.IO.Abstractions.IFileSystem</c>, and registers the real file system when there is none;
    /// it registers logging, which it writes files it could not read to.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="options">The folders the app state and the settings are kept in.</param>
    /// <returns>The same service collection, so registrations can continue.</returns>
    public static IServiceCollection AddSettingsAdapter(this IServiceCollection services, SettingsOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        services.TryAddSingleton<IFileSystem, FileSystem>();
        services.AddSingleton(options);
        services.AddSingleton<PendingFileWriter>();
        services.AddSingleton<IAppStateStore, AppStateStore>();
        services.AddSingleton<ISettingsStore, SettingsStore>();
        services.AddLogging();
        return services;
    }
}
