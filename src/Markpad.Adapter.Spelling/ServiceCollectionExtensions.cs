namespace Markpad.Adapter.Spelling;

using System;
using System.Runtime.Versioning;
using Markpad.Adapter.Spelling.Configuration;
using Markpad.Adapter.Spelling.Contracts;
using Markpad.Adapter.Spelling.Services;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the spelling adapter with dependency injection. Windows only: the checker is Windows' own, through COM,
/// while the contracts are plain data that every platform's caller can hold.
/// </summary>
[SupportedOSPlatform("windows")]
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ISpelling"/> as a singleton, and logging, which it writes a missing or failed checker to.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="options">The language words are checked in.</param>
    /// <returns>The same service collection, so registrations can continue.</returns>
    public static IServiceCollection AddSpellingAdapter(this IServiceCollection services, SpellingOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        services.AddSingleton(options);
        services.AddSingleton<ISpelling, WindowsSpelling>();
        services.AddLogging();
        return services;
    }
}
