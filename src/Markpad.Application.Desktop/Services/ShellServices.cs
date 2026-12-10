namespace Markpad.Application.Desktop.Services;

using System;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Logging.Contracts;
using Markpad.Adapter.Shell.Contracts;
using Markpad.Adapter.Updates.Contracts;

/// <summary>
/// What the window's menu reaches outside the documents: the settings file, Windows' file associations, updates, and
/// what Report a problem opens.
/// </summary>
internal sealed record ShellServices
{
    /// <summary>
    /// Gets what finds, downloads and installs updates.
    /// </summary>
    required public IAppUpdates Updates { get; init; }

    /// <summary>
    /// Gets the settings file, which the settings window's Edit settings.json opens in a tab.
    /// </summary>
    required public DocumentPath SettingsFile { get; init; }

    /// <summary>
    /// Gets the folder the log files are written to, which Report a problem opens (PRD QUAL-4).
    /// </summary>
    required public LogFolder Logs { get; init; }

    /// <summary>
    /// Gets the address of a new issue on GitHub, with this version and system filled in, which Report a problem
    /// opens.
    /// </summary>
    required public Uri ProblemReport { get; init; }

    /// <summary>
    /// Gets what registers Markpad with Windows' Default apps, or <see langword="null"/> on a system other than
    /// Windows.
    /// </summary>
    public IFileAssociations? Associations { get; init; }
}
