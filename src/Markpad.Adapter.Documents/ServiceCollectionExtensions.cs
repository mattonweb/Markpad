namespace Markpad.Adapter.Documents;

using System;
using System.IO.Abstractions;
using Markpad.Adapter.Documents.Configuration;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Documents.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// Registers the documents adapter with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IDocumentStore"/> and <see cref="IChangeApplier"/> as singletons. The adapter uses the
    /// registered <c>System.IO.Abstractions.IFileSystem</c>, and registers the real file system when there is none;
    /// it registers logging, which it writes failed reads and saves to.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="options">The fallback code page and the session store's folder.</param>
    /// <returns>The same service collection, so registrations can continue.</returns>
    public static IServiceCollection AddDocumentsAdapter(this IServiceCollection services, DocumentsOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        services.TryAddSingleton<IFileSystem, FileSystem>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(options);
        services.AddSingleton<RealPathResolver>();
        services.AddSingleton<TextDecoder>();
        services.AddSingleton<AtomicFileWriter>();
        services.AddSingleton<IDocumentStore, DocumentStore>();
        services.AddSingleton<IFileWriter, FileWriter>();
        services.AddSingleton<IAttachmentWriter, AttachmentWriter>();
        services.AddSingleton<IFolderReader, FolderReader>();
        services.AddSingleton<IChangeApplier, ChangeApplier>();
        services.AddSingleton<IDocumentWatcher, DocumentWatcher>();
        services.AddSingleton<ISessionStore, SessionStore>();
        services.AddLogging();
        return services;
    }
}
