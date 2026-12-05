namespace Markpad.Adapter.Markdown;

using System;
using System.IO.Abstractions;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Markdown.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// Registers the Markdown adapter with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IMarkdownRenderer"/>, <see cref="ILivePreviewMapper"/> and <see cref="IImageReader"/> as
    /// singletons that share one record of the image tokens each render issued, and <see cref="IRenderAssetReader"/>.
    /// The adapter needs no configuration. It uses the registered <c>System.IO.Abstractions.IFileSystem</c>, and
    /// registers the real file system when there is none.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, so registrations can continue.</returns>
    public static IServiceCollection AddMarkdownAdapter(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<IFileSystem, FileSystem>();
        services.AddSingleton<HtmlBodySanitizer>();
        services.AddSingleton<ImageAddressRewriter>();
        services.AddSingleton<LinkReader>();
        services.AddSingleton<HtmlBodyComposer>();
        services.AddSingleton<ImageCatalog>();
        services.AddSingleton<IMarkdownRenderer, MarkdownRenderer>();
        services.AddSingleton<LivePreviewWidgets>();
        services.AddSingleton<LivePreviewInlines>();
        services.AddSingleton<LivePreviewBlocks>();
        services.AddSingleton<ILivePreviewMapper, LivePreviewMapper>();
        services.AddSingleton<IImageReader, ImageReader>();
        services.AddSingleton<IRenderAssetReader, RenderAssetReader>();
        return services;
    }
}
