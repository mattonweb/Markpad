namespace Markpad.Application.Desktop.ViewModels;

using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.Services;

/// <summary>
/// The window's services and the helpers the window's view model acts through.
/// </summary>
internal sealed record WindowParts
{
    /// <summary>
    /// Gets the window's dialogs and Windows' handlers.
    /// </summary>
    required public IWindowServices Window { get; init; }

    /// <summary>
    /// Gets what shows tabs on the document page.
    /// </summary>
    required public TabPresenter Presenter { get; init; }

    /// <summary>
    /// Gets what keeps the selected Live Preview tab's map current.
    /// </summary>
    required public LivePreviewPresenter Preview { get; init; }

    /// <summary>
    /// Gets what saves tabs, asking where when needed.
    /// </summary>
    required public TabSaver Saver { get; init; }

    /// <summary>
    /// Gets what follows the page's links.
    /// </summary>
    required public LinkFollower Links { get; init; }

    /// <summary>
    /// Gets what answers the page when the pointer rests on a link.
    /// </summary>
    required public LinkPreviewer Previews { get; init; }

    /// <summary>
    /// Gets what checks the selected YAML or TOML tab's syntax and hands the problems to the page and the status bar.
    /// </summary>
    required public SyntaxPresenter Syntax { get; init; }

    /// <summary>
    /// Gets what exports the selected tab to HTML.
    /// </summary>
    required public DocumentExporter Exporter { get; init; }

    /// <summary>
    /// Gets the settings in effect, which say the mode a file or a new tab opens in.
    /// </summary>
    required public ISettingsStore Settings { get; init; }
}
