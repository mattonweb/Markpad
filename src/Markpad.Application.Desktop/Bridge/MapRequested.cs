namespace Markpad.Application.Desktop.Bridge;

using Markpad.Adapter.Documents.Contracts;

/// <summary>
/// The cursor left a line the newest Live Preview map does not cover yet: the host maps now, without the pause
/// (docs/SDD.md section 4.4). The page sends its waiting edits first.
/// </summary>
internal sealed record MapRequested : PageMessage
{
    /// <summary>
    /// Gets the tab.
    /// </summary>
    required public TabId Tab { get; init; }
}
