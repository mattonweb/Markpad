namespace Markpad.Adapter.Markdown.Services;

using System;
using System.Globalization;
using System.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Markdig.Extensions.TaskLists;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markpad.Adapter.Markdown.DTOs;

/// <summary>
/// Lets the page tick a document's tasks in Read mode (PRD NAV-9): each task's box says where its <c>[</c> is in the
/// text, and is left enabled. Every other checkbox stays read-only: front matter's, raw HTML's, and those of an
/// embedded note, whose text is in another file.
/// </summary>
/// <remarks>
/// It takes two steps, since the sanitizer comes between them. <see cref="Mark"/> writes each offset behind the
/// render's own secret, and <see cref="Enable"/> trusts only a box that carries it.
/// </remarks>
internal static class TaskBoxes
{
    #region Public Fields

    /// <summary>
    /// The attribute that holds the offset of a task's <c>[</c> in the rendered HTML.
    /// </summary>
    public const string AttributeName = "data-task-from";

    #endregion

    #region Public Methods

    /// <summary>
    /// Marks the box of each task in a document with its offset, before the document is written as HTML.
    /// </summary>
    /// <param name="document">The parsed document, without the notes it embeds.</param>
    /// <param name="mark">The render's secret.</param>
    public static void Mark(MarkdownDocument document, TaskMark mark)
    {
        ArgumentNullException.ThrowIfNull(document);
        foreach (TaskList task in document.Descendants<TaskList>())
        {
            string offset = task.Span.Start.ToString(CultureInfo.InvariantCulture);
            task.GetAttributes().AddProperty(AttributeName, Prefix(mark) + offset);
        }
    }

    /// <summary>
    /// Enables the boxes <see cref="Mark"/> marked, and takes the attribute off every other element.
    /// </summary>
    /// <param name="document">The render's HTML, sanitized, with every checkbox disabled.</param>
    /// <param name="mark">The render's secret.</param>
    public static void Enable(IHtmlDocument document, TaskMark mark)
    {
        ArgumentNullException.ThrowIfNull(document);
        string prefix = Prefix(mark);
        foreach (IElement element in document.QuerySelectorAll("[" + AttributeName + "]").ToArray())
        {
            string value = element.GetAttribute(AttributeName) ?? string.Empty;
            if (!value.StartsWith(prefix, StringComparison.Ordinal))
            {
                element.RemoveAttribute(AttributeName);
                continue;
            }

            element.SetAttribute(AttributeName, value.Substring(prefix.Length));
            element.RemoveAttribute("disabled");
            element.SetAttribute("aria-label", "Task");
        }
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Writes a render's secret as the start of an attribute's value.
    /// </summary>
    /// <param name="mark">The render's secret.</param>
    /// <returns>The text before the offset.</returns>
    private static string Prefix(TaskMark mark)
    {
        return mark.Secret.ToString("N") + ":";
    }

    #endregion
}
