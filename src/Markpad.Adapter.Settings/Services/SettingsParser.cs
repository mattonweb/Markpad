namespace Markpad.Adapter.Settings.Services;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// Reads the settings from <c>settings.json</c>'s object one key at a time (PRD UI-3): a key that is missing has its
/// default; a key whose value has the wrong type or is out of range has its default and is reported; a key Markpad
/// does not know is reported and kept in the file.
/// </summary>
internal static class SettingsParser
{
    #region Public Methods

    /// <summary>
    /// Reads the settings from the file's object.
    /// </summary>
    /// <param name="file">The file's top-level object.</param>
    /// <returns>The settings and the keys that were ignored, in the file's order.</returns>
    public static SettingsLoad Parse(JsonObject file)
    {
        ArgumentNullException.ThrowIfNull(file);
        Dictionary<string, string> reasons = new Dictionary<string, string>(StringComparer.Ordinal);
        AppSettings fallback = AppSettings.Default;
        AppSettings settings = new AppSettings
        {
            OpenMode = Choice(file, SettingKeys.OpenMode, SettingChoices.OpenModes, fallback.OpenMode, reasons),
            NewTabMode = Choice(file, SettingKeys.NewTabMode, SettingChoices.NewTabModes, fallback.NewTabMode, reasons),
            NewFileEncoding = Choice(
                file,
                SettingKeys.NewFileEncoding,
                SettingChoices.NewFileEncodings,
                fallback.NewFileEncoding,
                reasons),
            NewFileLineEnding = Choice(
                file,
                SettingKeys.NewFileLineEnding,
                SettingChoices.NewFileLineEndings,
                fallback.NewFileLineEnding,
                reasons),
            RestoreSession = Flag(file, SettingKeys.RestoreSession, fallback.RestoreSession, reasons),
            Theme = Choice(file, SettingKeys.Theme, SettingChoices.Themes, fallback.Theme, reasons),
            AllowRemoteImages = Flag(file, SettingKeys.AllowRemoteImages, fallback.AllowRemoteImages, reasons),
            AttachmentFolder = Text(
                file,
                SettingKeys.AttachmentFolder,
                static text => new AttachmentFolderName(text),
                fallback.AttachmentFolder,
                reasons),
            EditorFontFamily = Text(
                file,
                SettingKeys.EditorFontFamily,
                static text => new EditorFontFamily(text),
                fallback.EditorFontFamily,
                reasons),
            EditorFontSize = Number(
                file,
                SettingKeys.EditorFontSize,
                static pixels => new EditorFontSize(pixels),
                fallback.EditorFontSize,
                reasons),
            LineNumbers = Flag(file, SettingKeys.LineNumbers, fallback.LineNumbers, reasons),
            WordWrap = Flag(file, SettingKeys.WordWrap, fallback.WordWrap, reasons),
            CheckSpelling = Flag(file, SettingKeys.CheckSpelling, fallback.CheckSpelling, reasons),
            PreviewSizeThreshold = Number(
                file,
                SettingKeys.PreviewSizeThreshold,
                static characters => new PreviewSizeThreshold(characters),
                fallback.PreviewSizeThreshold,
                reasons),
            CheckForUpdates = Flag(file, SettingKeys.CheckForUpdates, fallback.CheckForUpdates, reasons),
            PdfPaper = Choice(file, SettingKeys.PdfPaper, SettingChoices.PdfPapers, fallback.PdfPaper, reasons),
            PdfMargins = Choice(
                file,
                SettingKeys.PdfMargins,
                SettingChoices.PdfMarginChoices,
                fallback.PdfMargins,
                reasons),
            PdfPaperSize = Measures(
                file,
                SettingKeys.PdfPaperSize,
                ["width", "height"],
                static sides => new PdfPaperSize(sides[0], sides[1]),
                fallback.PdfPaperSize,
                reasons),
            PdfMarginSides = Measures(
                file,
                SettingKeys.PdfMarginSides,
                ["top", "right", "bottom", "left"],
                static sides => new PdfMarginSides(sides[0], sides[1], sides[2], sides[3]),
                fallback.PdfMarginSides,
                reasons),
        };
        return new SettingsLoad { Settings = settings, Issues = IssuesOf(file, reasons), Unreadable = false };
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Lists the ignored keys in the file's order: those whose value could not be used, and those Markpad does not
    /// know.
    /// </summary>
    /// <param name="file">The file's object.</param>
    /// <param name="reasons">Why each key with an unusable value was ignored.</param>
    /// <returns>The issues.</returns>
    private static ImmutableArray<SettingsIssue> IssuesOf(JsonObject file, Dictionary<string, string> reasons)
    {
        return file
            .Select(pair => pair.Key)
            .Where(key => reasons.ContainsKey(key) || !SettingKeys.Known.Contains(key))
            .Select(key => new SettingsIssue
            {
                Key = new SettingKey(key),
                Reason = reasons.GetValueOrDefault(key, "is not a Markpad setting"),
            })
            .ToImmutableArray();
    }

    /// <summary>
    /// Reads a choice spelled as one of its words.
    /// </summary>
    /// <typeparam name="TChoice">The choice's type.</typeparam>
    /// <param name="file">The file's object.</param>
    /// <param name="key">The key.</param>
    /// <param name="choices">The choices by their words.</param>
    /// <param name="fallback">The default.</param>
    /// <param name="reasons">Collects why a value was ignored.</param>
    /// <returns>The choice, or the default.</returns>
    private static TChoice Choice<TChoice>(
        JsonObject file,
        string key,
        FrozenDictionary<string, TChoice> choices,
        TChoice fallback,
        Dictionary<string, string> reasons)
        where TChoice : struct, Enum
    {
        if (!file.TryGetPropertyValue(key, out JsonNode? node))
        {
            return fallback;
        }

        string? word = node?.GetValueKind() == JsonValueKind.String ? node.GetValue<string>() : null;
        if (word is not null && choices.TryGetValue(word, out TChoice choice))
        {
            return choice;
        }

        reasons[key] = "must be one of " + string.Join(", ", choices.Keys.Select(static word => $"\"{word}\""));
        return fallback;
    }

    /// <summary>
    /// Reads <see langword="true"/> or <see langword="false"/>.
    /// </summary>
    /// <param name="file">The file's object.</param>
    /// <param name="key">The key.</param>
    /// <param name="fallback">The default.</param>
    /// <param name="reasons">Collects why a value was ignored.</param>
    /// <returns>The flag, or the default.</returns>
    private static bool Flag(JsonObject file, string key, bool fallback, Dictionary<string, string> reasons)
    {
        if (!file.TryGetPropertyValue(key, out JsonNode? node))
        {
            return fallback;
        }

        JsonValueKind? kind = node?.GetValueKind();
        if (kind == JsonValueKind.True || kind == JsonValueKind.False)
        {
            return kind == JsonValueKind.True;
        }

        reasons[key] = "must be true or false";
        return fallback;
    }

    /// <summary>
    /// Reads a string that a value type accepts.
    /// </summary>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="file">The file's object.</param>
    /// <param name="key">The key.</param>
    /// <param name="create">Makes the value; it throws <see cref="ArgumentException"/> for a string it refuses.</param>
    /// <param name="fallback">The default.</param>
    /// <param name="reasons">Collects why a value was ignored.</param>
    /// <returns>The value, or the default.</returns>
    private static TValue Text<TValue>(
        JsonObject file,
        string key,
        Func<string, TValue> create,
        TValue fallback,
        Dictionary<string, string> reasons)
    {
        if (!file.TryGetPropertyValue(key, out JsonNode? node))
        {
            return fallback;
        }

        if (node?.GetValueKind() != JsonValueKind.String)
        {
            reasons[key] = "must be a string";
            return fallback;
        }

        try
        {
            return create(node.GetValue<string>());
        }
        catch (ArgumentException)
        {
            reasons[key] = "is not a value Markpad can use";
            return fallback;
        }
    }

    /// <summary>
    /// Reads a whole number that a value type accepts.
    /// </summary>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="file">The file's object.</param>
    /// <param name="key">The key.</param>
    /// <param name="create">
    /// Makes the value; it throws <see cref="ArgumentOutOfRangeException"/> for a number out of range.
    /// </param>
    /// <param name="fallback">The default.</param>
    /// <param name="reasons">Collects why a value was ignored.</param>
    /// <returns>The value, or the default.</returns>
    private static TValue Number<TValue>(
        JsonObject file,
        string key,
        Func<int, TValue> create,
        TValue fallback,
        Dictionary<string, string> reasons)
    {
        if (!file.TryGetPropertyValue(key, out JsonNode? node))
        {
            return fallback;
        }

        if (node is not JsonValue value || !value.TryGetValue(out int number))
        {
            reasons[key] = "must be a whole number";
            return fallback;
        }

        try
        {
            return create(number);
        }
        catch (ArgumentOutOfRangeException)
        {
            reasons[key] = "is out of range: " + number.ToString(CultureInfo.InvariantCulture);
            return fallback;
        }
    }

    /// <summary>
    /// Reads an object of named numbers, such as a paper's width and height, that a value type accepts. The object
    /// must hold every name and nothing else.
    /// </summary>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="file">The file's object.</param>
    /// <param name="key">The key.</param>
    /// <param name="names">The numbers' names, in the order <paramref name="create"/> takes them.</param>
    /// <param name="create">
    /// Makes the value; it throws <see cref="ArgumentOutOfRangeException"/> for a number out of range.
    /// </param>
    /// <param name="fallback">The default.</param>
    /// <param name="reasons">Collects why a value was ignored.</param>
    /// <returns>The value, or the default.</returns>
    private static TValue Measures<TValue>(
        JsonObject file,
        string key,
        string[] names,
        Func<double[], TValue> create,
        TValue fallback,
        Dictionary<string, string> reasons)
    {
        if (!file.TryGetPropertyValue(key, out JsonNode? node))
        {
            return fallback;
        }

        double[]? numbers = node is JsonObject measures && measures.Count == names.Length
            ? NumbersOf(measures, names)
            : null;
        if (numbers is null)
        {
            reasons[key] = "must be an object with the numbers " + string.Join(", ", names);
            return fallback;
        }

        try
        {
            return create(numbers);
        }
        catch (ArgumentOutOfRangeException)
        {
            reasons[key] = "is out of range";
            return fallback;
        }
    }

    /// <summary>
    /// Reads the named numbers from an object.
    /// </summary>
    /// <param name="measures">The object.</param>
    /// <param name="names">The names.</param>
    /// <returns>The numbers in the names' order, or <see langword="null"/> when one is missing or not one.</returns>
    private static double[]? NumbersOf(JsonObject measures, string[] names)
    {
        double[] numbers = new double[names.Length];
        for (int index = 0; index < names.Length; index++)
        {
            if (measures[names[index]] is not JsonValue value || !value.TryGetValue(out double number))
            {
                return null;
            }

            numbers[index] = number;
        }

        return numbers;
    }

    #endregion
}
