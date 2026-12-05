namespace Markpad.Test.Unit;

using System;
using System.IO.Abstractions;
using Markpad.Adapter.Documents;
using Markpad.Adapter.Documents.Configuration;
using Markpad.Adapter.Documents.Contracts;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Builds the documents adapter the way the application registers it, over a fake file system, and holds the values
/// the adapter's tests share.
/// </summary>
internal static class DocumentsAdapterTestHost
{
    #region Public Fields

    /// <summary>
    /// The invented note most tests read and save, in an invented garden-notes folder.
    /// </summary>
    public static readonly DocumentPath Note = new DocumentPath(@"C:\garden\notes\plan.md");

    /// <summary>
    /// The options the tests register: Windows-1252 as the fallback code page, as on an English Windows.
    /// </summary>
    public static readonly DocumentsOptions Options = new DocumentsOptions
    {
        FallbackCodePage = new CodePage(1252),
        SessionFolder = new FolderPath(@"C:\Users\gardener\AppData\Local\Markpad\Session"),
    };

    #endregion Public Fields

    #region Public Methods

    /// <summary>
    /// Registers the adapter over a file system and builds the service provider. The caller disposes it.
    /// </summary>
    /// <param name="fileSystem">The file system the adapter reads and writes.</param>
    /// <returns>The service provider.</returns>
    public static ServiceProvider CreateProvider(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton(fileSystem);
        services.AddDocumentsAdapter(Options);
        return services.BuildServiceProvider();
    }

    #endregion Public Methods
}
