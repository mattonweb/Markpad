namespace Markpad.Adapter.Logging;

using System;
using System.IO.Abstractions;
using Markpad.Adapter.Logging.Configuration;
using Markpad.Adapter.Logging.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

/// <summary>
/// Registers the logging adapter with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers Microsoft.Extensions.Logging with a provider that writes Information and above to rolling files in
    /// the options' folder, which never take more than 2.5 MB (PRD QUAL-4). Every class then logs through an injected
    /// <c>ILogger&lt;T&gt;</c>. The adapter uses the registered <c>System.IO.Abstractions.IFileSystem</c> and
    /// <see cref="TimeProvider"/>, and registers the real ones when there are none.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="options">The folder the files are written to, and the home folder kept out of them.</param>
    /// <returns>The same service collection, so registrations can continue.</returns>
    public static IServiceCollection AddLoggingAdapter(this IServiceCollection services, LoggingOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        services.TryAddSingleton<IFileSystem, FileSystem>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(options);
        services.AddSingleton<LogFiles>();
        services.AddSingleton<RepeatFilter>();
        services.AddSingleton<PathScrubber>();
        services.AddSingleton<LogWriter>();
        services.AddLogging(static builder => builder.SetMinimumLevel(LogLevel.Information));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ILoggerProvider, LogFileProvider>());
        return services;
    }
}
