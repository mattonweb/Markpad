namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// A task's box, <c>[ ]</c> or <c>[x]</c>, which Live Preview draws as a checkbox. Clicking it changes the one
/// character between the brackets (PRD LIVE-4).
/// </summary>
public sealed record LivePreviewTask : LivePreviewEntry
{
    /// <summary>
    /// Gets a value indicating whether the task is done.
    /// </summary>
    required public bool IsChecked { get; init; }
}
