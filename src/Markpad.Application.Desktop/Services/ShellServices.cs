namespace Markpad.Application.Desktop.Services;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Shell.Contracts;

/// <summary>
/// What the window's menu reaches outside the documents: the settings file, and Windows' file associations.
/// </summary>
internal sealed record ShellServices
{
    /// <summary>
    /// Gets the settings file, which the settings window's Edit settings.json opens in a tab.
    /// </summary>
    required public DocumentPath SettingsFile { get; init; }

    /// <summary>
    /// Gets what registers Markpad with Windows' Default apps, or <see langword="null"/> on a system other than
    /// Windows.
    /// </summary>
    public IFileAssociations? Associations { get; init; }
}
