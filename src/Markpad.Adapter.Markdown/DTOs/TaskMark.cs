namespace Markpad.Adapter.Markdown.DTOs;

using System;

/// <summary>
/// One render's secret, written into each task's box so the box can be told from a checkbox in the document's raw
/// HTML, which cannot know it.
/// </summary>
internal readonly record struct TaskMark
{
    /// <summary>
    /// Gets a value made for the render.
    /// </summary>
    required public Guid Secret { get; init; }
}
