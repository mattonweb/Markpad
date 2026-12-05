namespace Markpad.Test.Integration;

using System;
using Markpad.Adapter.Documents;
using Markpad.Adapter.Documents.Configuration;
using Markpad.Adapter.Documents.Contracts;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Builds the documents adapter the way the application registers it, over the real file system and clock.
/// </summary>
internal static class DocumentsAdapterHost
{
    #region Public Fields

    /// <summary>
    /// How long a test waits for the watcher: well past its 500 ms debounce, for a busy machine.
    /// </summary>
    public static readonly TimeSpan WatchTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long a test waits to be sure the watcher reports nothing more.
    /// </summary>
    public static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(2);

    #endregion Public Fields

    #region Public Methods

    /// <summary>
    /// Registers the adapter with its session folder inside a temporary folder and builds the service provider. The
    /// caller disposes it.
    /// </summary>
    /// <param name="folder">The test's temporary folder.</param>
    /// <returns>The service provider.</returns>
    public static ServiceProvider CreateProvider(TemporaryFolder folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        DocumentsOptions options = new DocumentsOptions
        {
            FallbackCodePage = new CodePage(1252),
            SessionFolder = new FolderPath(folder.Combine("session")),
        };
        ServiceCollection services = new ServiceCollection();
        services.AddDocumentsAdapter(options);
        return services.BuildServiceProvider();
    }

    #endregion Public Methods
}
