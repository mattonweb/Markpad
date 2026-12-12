namespace Markpad.Application.Desktop.Services;

using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The services that turn a tab's text into something else: a rendered page, a Live Preview map, an export, or a
/// saved image and its link, or Markdown from pasted HTML; the folder listing the document bar's folders open; and a
/// link to a heading. The window takes them together.
/// </summary>
internal sealed record DocumentServices
{
    /// <summary>
    /// Gets the service that renders documents for Read mode.
    /// </summary>
    required public DocumentRenderer Renderer { get; init; }

    /// <summary>
    /// Gets the service that maps documents for Live Preview.
    /// </summary>
    required public DocumentMapper Mapper { get; init; }

    /// <summary>
    /// Gets the service that exports the selected tab to HTML.
    /// </summary>
    required public DocumentExporter Exporter { get; init; }

    /// <summary>
    /// Gets the service that saves pasted and dropped images.
    /// </summary>
    required public IAttachments Attachments { get; init; }

    /// <summary>
    /// Gets the service that writes pasted HTML as Markdown.
    /// </summary>
    required public IHtmlConverter Converter { get; init; }

    /// <summary>
    /// Gets the settings in effect, which say how files open and how long a text Live Preview shows.
    /// </summary>
    required public ISettingsStore Settings { get; init; }

    /// <summary>
    /// Gets what lists a folder for the folder list the document bar's folders open.
    /// </summary>
    required public IFolderReader Folders { get; init; }

    /// <summary>
    /// Gets what writes a link to a heading, which the outline copies.
    /// </summary>
    required public IHeadingLinkWriter HeadingLinks { get; init; }

    /// <summary>
    /// Gets what reads the note a link leads to, for its preview.
    /// </summary>
    required public INoteReader Notes { get; init; }

    /// <summary>
    /// Gets what checks a YAML or TOML tab's syntax, for the editor's underlines (PRD PLAIN-7).
    /// </summary>
    required public ISyntaxChecker Syntax { get; init; }
}
