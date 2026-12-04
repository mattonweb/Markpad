namespace Markpad.Adapter.Markdown;

using System;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the Markdown adapter with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IMarkdownRenderer"/> as a singleton. The adapter needs no configuration.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, so registrations can continue.</returns>
    public static IServiceCollection AddMarkdownAdapter(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IMarkdownRenderer>(static _ => new MarkdownRenderer(new HtmlBodySanitizer()));
        return services;
    }
}
