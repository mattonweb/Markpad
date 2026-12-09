namespace Markpad.Application.Desktop.Bridge;

using System.Collections.Generic;
using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The user dropped files on a tab, and WebView2 gave their paths: the host links each where it is when it is
/// already the document's, copies it into the attachment folder otherwise, and sends the links back to insert at the
/// cursor (PRD IMG-11, docs/SDD.md section 4.5).
/// </summary>
internal sealed record FilesDropped : PageMessage
{
    /// <summary>
    /// Gets the tab.
    /// </summary>
    required public TabId Tab { get; init; }

    /// <summary>
    /// Gets the dropped files, in the order they were dropped.
    /// </summary>
    required public IReadOnlyList<DocumentPath> Files { get; init; }
}
