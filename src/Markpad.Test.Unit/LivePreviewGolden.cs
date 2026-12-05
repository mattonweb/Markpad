namespace Markpad.Test.Unit;

using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Writes a Live Preview map as its golden file: one entry per line, with the text it covers, so a reviewer can read
/// it.
/// </summary>
internal static class LivePreviewGolden
{
    #region Private Fields

    /// <summary>
    /// Writes golden entries readably: no escaping beyond what JSON needs.
    /// </summary>
    private static readonly JsonSerializerOptions GoldenJson = new JsonSerializerOptions
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    #endregion

    #region Public Methods

    /// <summary>
    /// Writes a map as its golden file.
    /// </summary>
    /// <param name="map">The map.</param>
    /// <param name="text">The text it was made from.</param>
    /// <returns>The golden file's content.</returns>
    public static string Write(LivePreviewMap map, string text)
    {
        IEnumerable<string> lines = map.Entries
            .Select(entry => JsonSerializer.Serialize(Describe(entry, text), GoldenJson));
        return "[\n  " + string.Join(",\n  ", lines) + "\n]\n";
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Describes one entry for the golden file. A callout's kind and a widget's links are written only when there.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <param name="text">The text the map was made from.</param>
    /// <returns>The entry's members, in a fixed order.</returns>
    private static Dictionary<string, object?> Describe(LivePreviewEntry entry, string text)
    {
        int from = entry.Range.From.Value;
        int to = entry.Range.To.Value;
        Dictionary<string, object?> members = new Dictionary<string, object?>
        {
            ["from"] = from,
            ["to"] = to,
            ["text"] = text.Substring(from, to - from),
        };
        switch (entry)
        {
            case LivePreviewStyle style:
                DescribeStyle(style, members);
                break;
            case LivePreviewHidden:
                members["hidden"] = true;
                break;
            case LivePreviewBullet:
                members["bullet"] = true;
                break;
            case LivePreviewTask task:
                members["task"] = task.IsChecked ? "checked" : "unchecked";
                break;
            case LivePreviewWidget widget:
                DescribeWidget(widget, members);
                break;
        }

        return members;
    }

    /// <summary>
    /// Describes a style.
    /// </summary>
    /// <param name="style">The style.</param>
    /// <param name="members">The entry's members, added to.</param>
    private static void DescribeStyle(LivePreviewStyle style, Dictionary<string, object?> members)
    {
        members["style"] = style.Kind.ToString();
        members["address"] = style.Address?.Value;
        if (style.Callout is { } callout)
        {
            members["callout"] = callout.ToString();
        }
    }

    /// <summary>
    /// Describes a widget.
    /// </summary>
    /// <param name="widget">The widget.</param>
    /// <param name="members">The entry's members, added to.</param>
    private static void DescribeWidget(LivePreviewWidget widget, Dictionary<string, object?> members)
    {
        members["widget"] = widget.Placement.ToString();
        members["html"] = widget.Html.Value;
        if (widget.Links.Length > 0)
        {
            members["links"] = widget.Links.Select(static link => link.Value).ToArray();
        }
    }

    #endregion
}
