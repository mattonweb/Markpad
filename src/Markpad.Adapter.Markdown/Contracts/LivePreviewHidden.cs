namespace Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Markdown syntax that Live Preview hides, such as <c>**</c> or <c>](notes.md)</c>, except on the lines the cursor or
/// the selection touches (PRD LIVE-1).
/// </summary>
public sealed record LivePreviewHidden : LivePreviewEntry
{
}
