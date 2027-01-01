namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Updates.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The notice bar's messages: why a file did not open or save, what changed on disk, why an image was not saved, and
/// what a check for updates found.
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
                $"Markpad cannot open {path.Value}: the system refused to read it.",
        };
    }

    /// <summary>
    /// Says that a folder dropped on the window does not open (PRD OPEN-5).
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The notice.</returns>
    public static string Folder(DocumentPath folder)
    {
        return $"Markpad cannot open {folder.Value}: it is a folder. Drop the files in it instead.";
    }

    /// <summary>
    /// Says why a tab's file was not read again in another encoding (PRD EDIT-16).
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="encoding">The encoding's name.</param>
    /// <param name="outcome">The workspace's refusal.</param>
    /// <returns>The notice.</returns>
    public static string Reopen(DocumentPath path, string encoding, OpenOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        return outcome.Status == OpenStatus.NotText
            ? $"Markpad did not reopen {Path.GetFileName(path.Value)}: it is not text in {encoding}."
            : Refusal(path, outcome);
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
    /// <param name="shown">How the page shows it.</param>
    /// <param name="outcome">How its render or map went, or <see langword="null"/> when it has none yet.</param>
    /// <returns>The notice, or an empty string.</returns>
    public static string Shown(TabSnapshot tab, PageMode shown, RenderOutcome? outcome)
    {
        ArgumentNullException.ThrowIfNull(tab);
        if (outcome == RenderOutcome.NestedTooDeeply)
        {
            return "This document nests too deeply to show. "
                + "Markpad shows nothing rather than risk running out of memory.";
        }

        if (tab.Mode == TabMode.LivePreview && shown == PageMode.Source)
        {
            return "This file is longer than Live Preview shows, so Markpad shows it as Markdown source. "
                + "The previewSizeThreshold setting sets the limit.";
        }

        return tab.ReadOnly
            ? "Some characters in this file could not be read in its encoding, so Markpad opened it read-only. "
                + "The encoding menu in the status bar can reopen it with another."
            : Disk(tab);
    }

    /// <summary>
    /// Says which keys of the settings file Markpad ignored, or that it could not read the file at all (PRD UI-3).
    /// </summary>
    /// <param name="load">The settings as read.</param>
    /// <returns>The notice, or an empty string when every key was used.</returns>
    public static string Settings(SettingsLoad load)
    {
        ArgumentNullException.ThrowIfNull(load);
        if (load.Unreadable)
        {
            return "settings.json is not valid JSON, so Markpad is using its default settings. "
                + "Markpad will not change the file until it is fixed.";
        }

        string ignored = string.Join("; ", load.Issues.Select(static issue => $"\"{issue.Key.Value}\" {issue.Reason}"));
        return load.Issues.IsEmpty
            ? string.Empty
            : $"Markpad ignored part of settings.json and used the default instead: {ignored}.";
    }

    /// <summary>
    /// Says why settings were not saved.
    /// </summary>
    /// <param name="status">How saving went.</param>
    /// <returns>The notice, or an empty string when they were saved.</returns>
    public static string SettingsSave(SettingsSaveStatus status)
    {
        return status switch
        {
            SettingsSaveStatus.Unreadable =>
                "settings.json is not valid JSON, so Markpad did not change it. "
                + "Fix the file, or delete it, and try again.",
            SettingsSaveStatus.Failed =>
                "The system refused to write settings.json, so the settings are unchanged.",
            _ =>
                string.Empty,
        };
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
                $"Markpad did not save {name}: some characters cannot be written in the file's encoding. Choose "
                    + "UTF-8 in the status bar to keep them.",
            TabSaveStatus.Refused =>
                $"Markpad could not save {name}: the system refused to write it. Your text is kept.",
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
                "Save the document first: Markpad links images and files from the folder it is saved in.",
            AttachStatus.NotAnImage =>
                "Markpad did not add the file: only PNG, JPEG, GIF, WebP, SVG, BMP and AVIF images can be added.",
            AttachStatus.TooLarge =>
                "Markpad did not add the image: it is larger than 50 MB.",
            _ =>
                "Markpad could not save the image: the system refused to write it in the assets folder.",
        };
    }

    /// <summary>
    /// Says that an update is downloaded and when it installs (PRD UPD-3).
    /// </summary>
    /// <param name="check">The check that found it.</param>
    /// <returns>The notice.</returns>
    public static string UpdateReady(UpdateCheck check)
    {
        ArgumentNullException.ThrowIfNull(check);
        return $"Markpad {check.Version?.Value} is ready. It installs when you quit, or restart now.";
    }

    /// <summary>
    /// Says what a check the user asked for found, when no update is ready (PRD UPD-2).
    /// </summary>
    /// <param name="check">The check.</param>
    /// <returns>The notice.</returns>
    public static string UpdateCheck(UpdateCheck check)
    {
        ArgumentNullException.ThrowIfNull(check);
        return check.Status switch
        {
            UpdateStatus.UpToDate =>
                $"Markpad {check.Version?.Value} is the latest version.",
            UpdateStatus.NotInstalled =>
                "Only Markpad installed by its installer updates itself. This copy was built or unzipped by hand.",
            UpdateStatus.Ready =>
                UpdateReady(check),
            _ =>
                "Markpad could not check for updates. Check the connection, then try again.",
        };
    }

    #endregion Public Methods
}
