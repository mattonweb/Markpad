namespace Markpad.Orchestrator.Export;

using System;
using Markpad.Orchestrator.Export.Contracts;
using Markpad.Orchestrator.Export.Services;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the export orchestrator. The caller registers the Markdown and documents adapters it works across.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IHtmlExporter"/> and the services behind it.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddExportOrchestrator(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<ExportAssets>();
        services.AddSingleton<IHtmlExporter, HtmlExporter>();
        return services;
    }
}
