namespace Markpad.Test.Unit.Orchestrator.Export;

using System;
using System.IO.Abstractions;
using Markpad.Adapter.Documents;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown;
using Markpad.Orchestrator.Export;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Builds the export orchestrator the way the application registers it, over the real Markdown and documents
/// adapters on a fake file system.
/// </summary>
internal static class ExportTestHost
{
    #region Public Fields

    /// <summary>
    /// The invented note the tests export.
    /// </summary>
    public static readonly DocumentPath Source = new DocumentPath(@"C:\garden\notes\plan.md");

    /// <summary>
    /// The HTML file the tests export to.
    /// </summary>
    public static readonly DocumentPath Target = new DocumentPath(@"C:\garden\export\plan.html");

    #endregion Public Fields

    #region Public Methods

    /// <summary>
    /// Registers the adapters and the orchestrator and builds the service provider. The caller disposes it.
    /// </summary>
    /// <param name="fileSystem">The file system.</param>
    /// <returns>The service provider.</returns>
    public static ServiceProvider CreateProvider(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton(fileSystem);
        services.AddMarkdownAdapter();
        services.AddDocumentsAdapter(DocumentsAdapterTestHost.Options);
        services.AddExportOrchestrator();
        return services.BuildServiceProvider();
    }

    #endregion Public Methods
}
