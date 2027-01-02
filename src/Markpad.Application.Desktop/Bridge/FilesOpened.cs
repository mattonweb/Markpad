namespace Markpad.Application.Desktop.Bridge;

using System.Collections.Generic;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The user dropped files on a tab not in the Markdown editor, and WebView2 gave their paths: the host opens each in a
/// tab (PRD OPEN-5). Files dropped on the Markdown editor come as <see cref="FilesDropped"/> instead, to be linked.
/// </summary>
internal sealed record FilesOpened : PageMessage
{
    /// <summary>
    /// Gets the dropped files, in the order they were dropped.
    /// </summary>
    required public IReadOnlyList<DocumentPath> Files { get; init; }
}
