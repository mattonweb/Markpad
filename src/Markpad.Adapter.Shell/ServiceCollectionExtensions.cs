namespace Markpad.Adapter.Shell;

using System;
using Markpad.Adapter.Shell.Configuration;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Adapter.Shell.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// Registers the shell adapter with dependency injection. Windows only.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IInstanceChannel"/>, <see cref="IFileAssociations"/>, <see cref="IApplicationRestart"/>,
    /// <see cref="IOpenDialog"/> and <see cref="ISaveDialog"/> as singletons, and logging, which it writes refused
    /// registrations and failed dialogs to.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="options">The instance's name and the program's path.</param>
    /// <returns>The same service collection, so registrations can continue.</returns>
    public static IServiceCollection AddShellAdapter(this IServiceCollection services, ShellOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        services.AddSingleton(options);
        services.TryAddSingleton<INativeShell, NativeShell>();
        services.TryAddSingleton<ICurrentUserRegistry, CurrentUserRegistry>();
        services.AddSingleton<IInstanceChannel, InstanceChannel>();
        services.AddSingleton<IFileAssociations, FileAssociations>();
        services.AddSingleton<IApplicationRestart, ApplicationRestart>();
        services.AddSingleton<IOpenDialog, WindowsOpenDialog>();
        services.AddSingleton<ISaveDialog, WindowsSaveDialog>();
        services.AddLogging();
        return services;
    }
}
