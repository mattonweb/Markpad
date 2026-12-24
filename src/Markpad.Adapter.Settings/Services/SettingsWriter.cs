namespace Markpad.Adapter.Settings.Services;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// Writes settings into <c>settings.json</c>'s object. A setting that differs from its default is written; one equal
/// to its default is taken out, so a later default reaches the user. Keys Markpad does not know are kept as they are.
/// </summary>
internal static class SettingsWriter
{
    /// <summary>
    /// The file's JSON: indented, with quotes and other characters written as themselves, since the file is read by
    /// people and by Markpad, never by a browser.
    /// </summary>
    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    #region Public Methods

    /// <summary>
    /// Writes settings into the file's object, and names the schema when the object names none.
    /// </summary>
    /// <param name="file">The file's object as it is, or a new one when there is no file.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="schema">The schema's address, or <see langword="null"/> to name none.</param>
    /// <returns>The file's text.</returns>
    public static string Write(JsonObject file, AppSettings settings, Uri? schema)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(settings);
        if (schema is not null && !file.ContainsKey(SettingKeys.Schema))
        {
            file.Insert(0, SettingKeys.Schema, schema.AbsoluteUri);
        }

        AppSettings fallback = AppSettings.Default;
        Put(file, SettingKeys.OpenMode, settings.OpenMode, fallback.OpenMode, Word(SettingChoices.OpenModes));
        Put(file, SettingKeys.NewTabMode, settings.NewTabMode, fallback.NewTabMode, Word(SettingChoices.NewTabModes));
        Put(
            file,
            SettingKeys.NewFileEncoding,
            settings.NewFileEncoding,
            fallback.NewFileEncoding,
            Word(SettingChoices.NewFileEncodings));
        Put(
            file,
            SettingKeys.NewFileLineEnding,
            settings.NewFileLineEnding,
            fallback.NewFileLineEnding,
            Word(SettingChoices.NewFileLineEndings));
        Put(file, SettingKeys.RestoreSession, settings.RestoreSession, fallback.RestoreSession, Flag);
        Put(file, SettingKeys.Theme, settings.Theme, fallback.Theme, Word(SettingChoices.Themes));
        Put(file, SettingKeys.AllowRemoteImages, settings.AllowRemoteImages, fallback.AllowRemoteImages, Flag);
        Put(
            file,
            SettingKeys.AttachmentFolder,
            settings.AttachmentFolder,
            fallback.AttachmentFolder,
            static folder => folder.Value.Replace('\\', '/'));
        Put(
            file,
            SettingKeys.EditorFontFamily,
            settings.EditorFontFamily,
            fallback.EditorFontFamily,
            static font => font.Value);
        Put(
            file,
            SettingKeys.EditorFontSize,
            settings.EditorFontSize,
            fallback.EditorFontSize,
            static size => size.Pixels);
        Put(file, SettingKeys.LineNumbers, settings.LineNumbers, fallback.LineNumbers, Flag);
        Put(file, SettingKeys.WordWrap, settings.WordWrap, fallback.WordWrap, Flag);
        Put(file, SettingKeys.CheckSpelling, settings.CheckSpelling, fallback.CheckSpelling, Flag);
        Put(
            file,
            SettingKeys.PreviewSizeThreshold,
            settings.PreviewSizeThreshold,
            fallback.PreviewSizeThreshold,
            static limit => limit.Characters);
        Put(file, SettingKeys.CheckForUpdates, settings.CheckForUpdates, fallback.CheckForUpdates, Flag);
        Put(file, SettingKeys.PdfPaper, settings.PdfPaper, fallback.PdfPaper, Word(SettingChoices.PdfPapers));
        Put(
            file,
            SettingKeys.PdfMargins,
            settings.PdfMargins,
            fallback.PdfMargins,
            Word(SettingChoices.PdfMarginChoices));
        Put(
            file,
            SettingKeys.PdfPaperSize,
            settings.PdfPaperSize,
            fallback.PdfPaperSize,
            static size => new JsonObject { ["width"] = size.Width, ["height"] = size.Height });
        Put(
            file,
            SettingKeys.PdfMarginSides,
            settings.PdfMarginSides,
            fallback.PdfMarginSides,
            static sides => new JsonObject
            {
                ["top"] = sides.Top,
                ["right"] = sides.Right,
                ["bottom"] = sides.Bottom,
                ["left"] = sides.Left,
            });
        return file.ToJsonString(Json);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Gives a flag's JSON.
    /// </summary>
    /// <param name="flag">The flag.</param>
    /// <returns><c>true</c> or <c>false</c>.</returns>
    private static JsonNode Flag(bool flag)
    {
        return JsonValue.Create(flag);
    }

    /// <summary>
    /// Gives what writes a choice as its word.
    /// </summary>
    /// <typeparam name="TChoice">The choice's type.</typeparam>
    /// <param name="choices">The choices by their words.</param>
    /// <returns>What writes the choice.</returns>
    private static Func<TChoice, JsonNode?> Word<TChoice>(FrozenDictionary<string, TChoice> choices)
        where TChoice : struct, Enum
    {
        return choice => SettingChoices.WordFor(choices, choice);
    }

    /// <summary>
    /// Writes one setting, or takes it out when it has its default.
    /// </summary>
    /// <typeparam name="TValue">The setting's type.</typeparam>
    /// <param name="file">The file's object.</param>
    /// <param name="key">The key.</param>
    /// <param name="value">The setting.</param>
    /// <param name="fallback">Its default.</param>
    /// <param name="write">Gives the JSON for the setting.</param>
    private static void Put<TValue>(
        JsonObject file,
        string key,
        TValue value,
        TValue fallback,
        Func<TValue, JsonNode?> write)
    {
        if (EqualityComparer<TValue>.Default.Equals(value, fallback))
        {
            file.Remove(key);
            return;
        }

        file[key] = write(value);
    }

    #endregion
}
