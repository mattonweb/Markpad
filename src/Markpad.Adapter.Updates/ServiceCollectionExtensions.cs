namespace Markpad.Adapter.Updates;

using System;
using Markpad.Adapter.Updates.Configuration;
using Markpad.Adapter.Updates.Contracts;
using Markpad.Adapter.Updates.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// Registers the updates adapter with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IAppUpdates"/> as a singleton, and logging, which it writes to.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="options">The repository whose releases hold the updates.</param>
    /// <returns>The same service collection, so registrations can continue.</returns>
    public static IServiceCollection AddUpdatesAdapter(this IServiceCollection services, UpdatesOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        services.AddSingleton(options);
        services.TryAddSingleton<IUpdateFeed, VelopackFeed>();
        services.AddSingleton<IAppUpdates, AppUpdates>();
        services.AddLogging();
        return services;
    }
}
