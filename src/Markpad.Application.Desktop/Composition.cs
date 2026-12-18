namespace Markpad.Application.Desktop;

using System;
using System.Globalization;
using System.IO;
using Markpad.Adapter.Documents;
using Markpad.Adapter.Documents.Configuration;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Logging;
using Markpad.Adapter.Logging.Configuration;
using Markpad.Adapter.Logging.Contracts;
using Markpad.Adapter.Markdown;
using Markpad.Adapter.Settings;
using Markpad.Adapter.Settings.Configuration;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Shell;
using Markpad.Adapter.Shell.Configuration;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Adapter.Spelling;
using Markpad.Adapter.Spelling.Configuration;
using Markpad.Adapter.Spelling.Contracts;
using Markpad.Adapter.Updates;
using Markpad.Adapter.Updates.Configuration;
using Markpad.Application.Desktop.Pages;
using Markpad.Application.Desktop.Services;
using Markpad.Orchestrator.Export;
using Markpad.Orchestrator.Workspace;
using Markpad.Orchestrator.Workspace.Configuration;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Markpad's composition root: registers every adapter, orchestrator and window service, with the folders each one
/// keeps its files in (docs/SDD.md section 7).
/// </summary>
internal static class Composition
{
    /// <summary>
    /// The name of the running instance's mutex and pipe, which a second start finds it by.
    /// </summary>
    private const string InstanceName = "Markpad";

    /// <summary>
    /// The GitHub repository whose releases hold Markpad's updates, which the release workflow publishes, and whose
    /// issues take problem reports.
    /// </summary>
    private const string ReleasesRepository = "https://github.com/mattonweb/Markpad";

    #region Public Methods

    /// <summary>
    /// Registers every service the app uses. Whether tabs are kept across restarts is read from the settings first,
    /// since the workspace takes it when it is created, so a change to it takes effect at the next start.
    /// </summary>
    /// <returns>The service provider. The caller disposes it when the app exits.</returns>
    public static ServiceProvider BuildServices()
    {
        ServiceCollection services = new ServiceCollection();
        services.AddLoggingAdapter(new LoggingOptions { Folder = LogFolder(), Home = HomeFolder() });
        services.AddMarkdownAdapter();
        services.AddDocumentsAdapter(CreateDocumentsOptions());
        services.AddSettingsAdapter(CreateSettingsOptions());
        services.AddWorkspaceOrchestrator(new WorkspaceOptions { RestoreSession = ReadRestoreSession() });
        services.AddExportOrchestrator();
        services.AddUpdatesAdapter(new UpdatesOptions { Repository = new Uri(ReleasesRepository) });
        if (OperatingSystem.IsWindows())
        {
            string program = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "Markpad.exe");
            services.AddShellAdapter(new ShellOptions
            {
                InstanceName = new InstanceName(InstanceName),
                Executable = new ExecutablePath(program),
            });
            services.AddSpellingAdapter(new SpellingOptions { Language = SpellingLanguage() });
        }

        services.AddSingleton<DocumentRenderer>();
        services.AddSingleton<DocumentMapper>();
        services.AddSingleton<DocumentExporter>();
        services.AddSingleton<DocumentAssetReader>();
        services.AddSingleton<RenderResources>();
        services.AddSingleton<PageResourceServer>();
        services.AddSingleton<PageLog>();
        services.AddSingleton<RunLog>();
        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Gets the settings file, which the settings window's Edit settings.json opens in a tab.
    /// </summary>
    /// <returns>The file's path.</returns>
    public static DocumentPath SettingsFile()
    {
        return new DocumentPath(Path.Combine(RoamingMarkpadFolder(), "settings.json"));
    }

    /// <summary>
    /// Gets the address of a new issue on GitHub, on the repository's bug form, with this version of Markpad and the
    /// system it runs on filled in. Nothing is sent: the user reads the form, attaches a log if they choose, and
    /// submits it themselves.
    /// </summary>
    /// <returns>The address.</returns>
    public static Uri ProblemReport()
    {
        string version = Uri.EscapeDataString(RunLog.Version);
        string system = Uri.EscapeDataString(RunLog.System);
        return new Uri($"{ReleasesRepository}/issues/new?template=bug.yml&version={version}&system={system}");
    }

    /// <summary>
    /// Gets the folder the log files are written to, which Report a problem opens: <c>Logs</c> in Markpad's local
    /// folder, which stays on this computer (PRD QUAL-4).
    /// </summary>
    /// <returns>The folder.</returns>
    public static LogFolder LogFolder()
    {
        return new LogFolder(Path.Combine(LocalMarkpadFolder(), "Logs"));
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads whether tabs are kept across restarts, through a settings store of its own, before the app's own exists.
    /// </summary>
    /// <returns>The setting, or its default when the file cannot be read.</returns>
    private static bool ReadRestoreSession()
    {
        ServiceCollection services = new ServiceCollection();
        services.AddSettingsAdapter(CreateSettingsOptions());
        using ServiceProvider provider = services.BuildServiceProvider();
        return provider.GetRequiredService<ISettingsStore>().Load().Settings.RestoreSession;
    }

    /// <summary>
    /// Gets the language words are checked in: Windows' display language, which WebView2 underlines words in too, or
    /// US English when the system names none.
    /// </summary>
    /// <returns>The language.</returns>
    private static LanguageTag SpellingLanguage()
    {
        string name = CultureInfo.CurrentUICulture.Name;
        return new LanguageTag(name.Length == 0 ? "en-US" : name);
    }

    /// <summary>
    /// Gets the user's home folder, which the log writes as <c>~</c>, since its name is usually the user's own.
    /// </summary>
    /// <returns>The folder, or <see langword="null"/> when the system names none.</returns>
    private static HomeFolder? HomeFolder()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Path.IsPathFullyQualified(home) ? new HomeFolder(home) : null;
    }

    /// <summary>
    /// Builds the documents adapter's options: the system's ANSI code page for files that are neither UTF-8 nor
    /// marked (PRD OPEN-8), and the session store in the local, unsynced application-data folder (PRD SESS-7).
    /// </summary>
    /// <returns>The options.</returns>
    private static DocumentsOptions CreateDocumentsOptions()
    {
        return new DocumentsOptions
        {
            FallbackCodePage = new CodePage(CultureInfo.CurrentCulture.TextInfo.ANSICodePage),
            SessionFolder = new FolderPath(Path.Combine(LocalMarkpadFolder(), "Session")),
        };
    }

    /// <summary>
    /// Builds the settings adapter's options: the app state in the local folder, which stays on this computer, and
    /// the settings in the roaming one, which follows the user; the schema beside the program, for editors that check
    /// the file (docs/SDD.md section 7).
    /// </summary>
    /// <returns>The options.</returns>
    private static SettingsOptions CreateSettingsOptions()
    {
        return new SettingsOptions
        {
            StateFolder = new StateFolder(LocalMarkpadFolder()),
            SettingsFolder = new StateFolder(RoamingMarkpadFolder()),
            SchemaAddress = new Uri(Path.Combine(AppContext.BaseDirectory, "settings.schema.json")),
        };
    }

    /// <summary>
    /// Gets Markpad's folder in the local, unsynced application-data folder, which holds the session store, the app
    /// state and WebView2's profile (PRD SESS-7, docs/SDD.md section 7). On Linux that is <c>~/.local/share</c>, which
    /// a new account may not have yet, and without <see cref="Environment.SpecialFolderOption.Create"/> .NET then
    /// gives no path at all.
    /// </summary>
    /// <returns>The folder's path.</returns>
    private static string LocalMarkpadFolder()
    {
        string localData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.Create);
        return Path.Combine(localData, "Markpad");
    }

    /// <summary>
    /// Gets Markpad's folder in the roaming application-data folder, which holds <c>settings.json</c>: on Linux,
    /// <c>~/.config</c>, made if a new account has none yet.
    /// </summary>
    /// <returns>The folder's path.</returns>
    private static string RoamingMarkpadFolder()
    {
        string roamingData = Environment.GetFolderPath(
            Environment.SpecialFolder.ApplicationData,
            Environment.SpecialFolderOption.Create);
        return Path.Combine(roamingData, "Markpad");
    }

    #endregion Private Methods
}
