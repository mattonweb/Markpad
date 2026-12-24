namespace Markpad.Application.Desktop.ViewModels;

using System;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Turns the settings for new files into the format an untitled tab starts with (PRD EDIT-17).
/// </summary>
internal static class NewFileFormats
{
    #region Public Methods

    /// <summary>
    /// Gets the format a new file is saved with.
    /// </summary>
    /// <param name="settings">The settings in effect.</param>
    /// <returns>The encoding, its byte-order mark and the line ending.</returns>
    public static FormatChoice FormatFor(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new FormatChoice
        {
            Encoding = settings.NewFileEncoding switch
            {
                NewFileEncoding.Utf16LittleEndian => CodePage.Utf16LittleEndian,
                NewFileEncoding.Utf16BigEndian => CodePage.Utf16BigEndian,
                _ => CodePage.Utf8,
            },
            ByteOrderMark = settings.NewFileEncoding != NewFileEncoding.Utf8,
            LineEnding = LineEndingFor(settings),
        };
    }

    /// <summary>
    /// Gets the ending a new file's lines take, which an opened file with no line breaks takes too.
    /// </summary>
    /// <param name="settings">The settings in effect.</param>
    /// <returns>The line ending.</returns>
    public static LineEnding LineEndingFor(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.NewFileLineEnding == NewFileLineEnding.LineFeed
            ? LineEnding.LineFeed
            : LineEnding.CarriageReturnLineFeed;
    }

    #endregion Public Methods
}
