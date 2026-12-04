namespace Markpad.Application.Desktop.Bridge;

using System;
using System.Collections.Generic;
using System.Text.Json;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// Reads the JSON messages the page sends. The page shows document content, so a message is checked field by field
/// and anything malformed is dropped rather than trusted.
/// </summary>
internal static class PageMessageReader
{
    #region Public Methods

    /// <summary>
    /// Reads one message.
    /// </summary>
    /// <param name="body">The message's JSON, as the page sent it.</param>
    /// <returns>
    /// The message, or <see langword="null"/> when it is malformed or of a type the host does not take.
    /// </returns>
    public static PageMessage? Read(string body)
    {
        ArgumentNullException.ThrowIfNull(body);
        try
        {
            using (JsonDocument document = JsonDocument.Parse(body))
            {
                return ReadMessage(document.RootElement);
            }
        }
        catch (JsonException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (KeyNotFoundException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads a message from its parsed JSON. Each reader throws when a field is missing or of the wrong kind.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The message, or <see langword="null"/> for a type the host does not take.</returns>
    private static PageMessage? ReadMessage(JsonElement message)
    {
        return message.GetProperty("type").GetString() switch
        {
            "ready" =>
                new PageReady(),
            "linkActivated" =>
                new LinkActivated { Tab = ReadTab(message), Address = new LinkAddress(ReadString(message, "href")) },
            "visibleRange" =>
                new VisibleRange
                {
                    Tab = ReadTab(message),
                    From = new SourceOffset(message.GetProperty("from").GetInt32()),
                    To = new SourceOffset(message.GetProperty("to").GetInt32()),
                },
            "shortcut" =>
                ReadShortcut(message),
            _ =>
                null,
        };
    }

    /// <summary>
    /// Reads a shortcut message.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The message, or <see langword="null"/> for a command the host does not take.</returns>
    private static ShortcutPressed? ReadShortcut(JsonElement message)
    {
        return ReadString(message, "command") switch
        {
            "open" =>
                new ShortcutPressed { Command = ShortcutCommand.Open },
            _ =>
                null,
        };
    }

    /// <summary>
    /// Reads a message's tab.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <returns>The tab.</returns>
    private static TabId ReadTab(JsonElement message)
    {
        return new TabId(message.GetProperty("tabId").GetInt32());
    }

    /// <summary>
    /// Reads a string field that must be present and not null.
    /// </summary>
    /// <param name="message">The message's root object.</param>
    /// <param name="name">The field's name.</param>
    /// <returns>The field's value.</returns>
    private static string ReadString(JsonElement message, string name)
    {
        string? value = message.GetProperty(name).GetString();
        ArgumentNullException.ThrowIfNull(value);
        return value;
    }

    #endregion Private Methods
}
