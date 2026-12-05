namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Globalization;
using System.IO;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The notice bar's messages: why a file did not open or save, what changed on disk, and why an image was not saved.
/// </summary>
internal static class Notices
{
    #region Public Methods

    /// <summary>
    /// Says why a file did not open (PRD OPEN-10, OPEN-11).
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="outcome">The workspace's refusal.</param>
    /// <returns>The notice.</returns>
    public static string Refusal(DocumentPath path, OpenOutcome outcome)
    {
        string megabytes = ((outcome.Size?.Bytes ?? 0) / 1048576.0).ToString("0.0", CultureInfo.CurrentCulture);
        return outcome.Status switch
        {
            OpenStatus.NotFound =>
                $"Markpad cannot open {path.Value}: the file does not exist.",
            OpenStatus.TooLarge =>
                $"Markpad cannot open {path.Value} ({megabytes} MB): Markpad opens files up to 10 MB.",
            OpenStatus.NotText =>
                $"Markpad cannot open {path.Value}: it is not a text file.",
            _ =>
                $"Markpad cannot open {path.Value}: Windows refused to read it.",
        };
    }

    /// <summary>
    /// Says what a tab's disk state means (PRD SAVE-5, SAVE-8, OPEN-10).
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The notice, or an empty string when the file is as shown.</returns>
    public static string Disk(TabSnapshot tab)
    {
        string name = Path.GetFileName(tab.Path?.Value) ?? string.Empty;
        return tab.Disk switch
        {
            DiskState.Missing =>
                $"{name} was deleted or renamed. Markpad still shows the text it last read; Save asks where to save it.",
            DiskState.TooLargeToReload =>
                $"{name} has grown past 10 MB, so Markpad cannot reload it. Markpad opens files up to 10 MB.",
            DiskState.ChangedOnDisk =>
                $"{name} was changed by another program. Reload shows its new text; Keep Mine keeps yours.",
            _ =>
                string.Empty,
        };
    }

    /// <summary>
    /// Says what the window notes about a shown tab: a render or map that was refused, a file opened read-only, a
    /// file too long for Live Preview, or its disk state.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="outcome">How its render or map went, or <see langword="null"/> when it has none yet.</param>
    /// <returns>The notice, or an empty string.</returns>
    public static string Shown(TabSnapshot tab, RenderOutcome? outcome)
    {
        ArgumentNullException.ThrowIfNull(tab);
        if (outcome == RenderOutcome.NestedTooDeeply)
        {
            return "This document nests too deeply to show. "
                + "Markpad shows nothing rather than risk running out of memory.";
        }

        if (tab.Mode == TabMode.LivePreview && TabPresenter.IsTooLongToPreview(tab))
        {
            return "This file is over 1 MB, so Markpad shows it as Markdown source: Live Preview is unavailable.";
        }

        return tab.ReadOnly
            ? "Some characters in this file could not be read in its encoding, so Markpad opened it read-only."
            : Disk(tab);
    }

    /// <summary>
    /// Says why a save did not happen.
    /// </summary>
    /// <param name="name">The tab's name.</param>
    /// <param name="status">How the save went.</param>
    /// <returns>The notice, or an empty string when it saved.</returns>
    public static string Save(string name, TabSaveStatus status)
    {
        return status switch
        {
            TabSaveStatus.Saved =>
                string.Empty,
            TabSaveStatus.Unencodable =>
                $"Markpad did not save {name}: some characters cannot be written in the file's encoding.",
            TabSaveStatus.Refused =>
                $"Markpad could not save {name}: Windows refused to write it. Your text is kept.",
            _ =>
                $"Markpad could not save {name}.",
        };
    }

    /// <summary>
    /// Says why a pasted or dropped image was not saved (PRD IMG-9).
    /// </summary>
    /// <param name="status">How saving went.</param>
    /// <returns>The notice, or an empty string when it was saved.</returns>
    public static string Attach(AttachStatus status)
    {
        return status switch
        {
            AttachStatus.Attached or AttachStatus.UnknownTab =>
                string.Empty,
            AttachStatus.Untitled =>
                "Save the document first: Markpad saves pasted images in an assets folder beside it.",
            AttachStatus.NotAnImage =>
                "Markpad did not add the file: only PNG, JPEG, GIF, WebP, SVG, BMP and AVIF images can be dropped.",
            AttachStatus.TooLarge =>
                "Markpad did not add the image: it is larger than 50 MB.",
            _ =>
                "Markpad could not save the image: Windows refused to write it in the assets folder.",
        };
    }

    #endregion Public Methods
}
