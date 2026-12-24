namespace Markpad.Test.Unit.Adapter.Settings.Services;

using System;
using System.IO;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Settings.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Contains unit tests for verifying how <see cref="SettingsStore"/> reads <c>settings.json</c> key by key and writes
/// it back without losing what the user wrote (PRD UI-2, UI-3).
/// </summary>
[TestClass]
public sealed class SettingsStoreTests
{
    /// <summary>
    /// The fake file system the store reads and writes.
    /// </summary>
    private MockFileSystem? _fileSystem;

    /// <summary>
    /// The adapter's services.
    /// </summary>
    private ServiceProvider? _provider;

    /// <summary>
    /// The store under test.
    /// </summary>
    private ISettingsStore? _store;

    #region Public Methods

    /// <summary>
    /// Registers the adapter over an empty fake file system before each test.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        this._fileSystem = new MockFileSystem();
        this._provider = SettingsTestHost.CreateProvider(this._fileSystem);
        this._store = this._provider.GetRequiredService<ISettingsStore>();
    }

    /// <summary>
    /// Disposes the adapter's services after each test.
    /// </summary>
    [TestCleanup]
    public void TestCleanup()
    {
        this._provider?.Dispose();
    }

    /// <summary>
    /// Unit test to verify that a first run, with no settings file, has the default settings and nothing to report.
    /// </summary>
    [TestMethod]
    public void Load_NoFile_IsDefault()
    {
        // Arrange (Given)
        ISettingsStore store = this._store!;

        // Act (When)
        SettingsLoad load = store.Load();

        // Assert (Then)
        Assert.AreEqual(
            AppSettings.Default,
            load.Settings,
            "A first run should have the default settings.");
        Assert.IsEmpty(
            load.Issues,
            "A missing file should not be reported.");
        Assert.IsFalse(
            load.Unreadable,
            "A missing file is not an unreadable one.");
    }

    /// <summary>
    /// Unit test to verify that a value Markpad cannot use falls back to its default for that key only, and is
    /// reported, while the file's other values are used.
    /// </summary>
    [TestMethod]
    public void Load_BadValue_FallsBackForThatKeyOnly()
    {
        // Arrange (Given)
        this.WriteSettings("{ \"theme\": \"purple\", \"editorFontSize\": 18, \"lineNumbers\": false }");

        // Act (When)
        SettingsLoad load = this._store!.Load();

        // Assert (Then)
        Assert.AreEqual(
            ThemeChoice.System,
            load.Settings.Theme,
            "The theme should fall back to its default.");
        Assert.AreEqual(
            18,
            load.Settings.EditorFontSize.Pixels,
            "The font size should be the file's.");
        Assert.IsFalse(
            load.Settings.LineNumbers,
            "Line numbers should be the file's.");
        CollectionAssert.AreEqual(
            new[] { "theme" },
            load.Issues.Select(issue => issue.Key.Value).ToArray(),
            "Only the theme should be reported.");
    }

    /// <summary>
    /// Unit test to verify that a number out of range falls back to its default and is reported.
    /// </summary>
    [TestMethod]
    public void Load_SizeOutOfRange_FallsBack()
    {
        // Arrange (Given)
        this.WriteSettings("{ \"editorFontSize\": 300 }");

        // Act (When)
        SettingsLoad load = this._store!.Load();

        // Assert (Then)
        Assert.AreEqual(
            EditorFontSize.Default,
            load.Settings.EditorFontSize,
            "The font size should fall back to its default.");
        Assert.HasCount(
            1,
            load.Issues,
            "The out-of-range size should be reported.");
    }

    /// <summary>
    /// Unit test to verify that a key that is not a setting is reported.
    /// </summary>
    [TestMethod]
    public void Load_UnknownKey_IsReported()
    {
        // Arrange (Given)
        this.WriteSettings("{ \"fontColour\": \"green\" }");

        // Act (When)
        SettingsLoad load = this._store!.Load();

        // Assert (Then)
        CollectionAssert.AreEqual(
            new[] { "fontColour" },
            load.Issues.Select(issue => issue.Key.Value).ToArray(),
            "The unknown key should be reported.");
    }

    /// <summary>
    /// Unit test to verify that a file that is not JSON gives the default settings and is reported as unreadable.
    /// </summary>
    [TestMethod]
    public void Load_BrokenJson_IsUnreadable()
    {
        // Arrange (Given)
        this.WriteSettings("{ \"theme\": \"dark\", ");

        // Act (When)
        SettingsLoad load = this._store!.Load();

        // Assert (Then)
        Assert.IsTrue(
            load.Unreadable,
            "A broken file should be reported as unreadable.");
        Assert.AreEqual(
            AppSettings.Default,
            load.Settings,
            "A broken file should give the default settings.");
    }

    /// <summary>
    /// Unit test to verify that saving never overwrites a file Markpad cannot read, so the user's text is not lost.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_BrokenJson_LeavesTheFile()
    {
        // Arrange (Given)
        const string Broken = "{ \"theme\": \"dark\", ";
        this.WriteSettings(Broken);

        // Act (When)
        SettingsSaveStatus status = await this._store!.SaveAsync(AppSettings.Default);
        string kept = await this._fileSystem!.File.ReadAllTextAsync(SettingsTestHost.SettingsPath);

        // Assert (Then)
        Assert.AreEqual(
            SettingsSaveStatus.Unreadable,
            status,
            "Saving over a broken file should be refused.");
        Assert.AreEqual(
            Broken,
            kept,
            "The broken file should be left as it was.");
    }

    /// <summary>
    /// Unit test to verify that saving keeps the keys Markpad does not know, writes the changed setting, and leaves
    /// out a setting equal to its default.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_KeepsUnknownKeysAndDropsDefaults()
    {
        // Arrange (Given)
        this.WriteSettings("{ \"fontColour\": \"green\", \"wordWrap\": false }");
        AppSettings dark = Dark(AppSettings.Default);

        // Act (When)
        SettingsSaveStatus status = await this._store!.SaveAsync(dark);
        string text = await this._fileSystem!.File.ReadAllTextAsync(SettingsTestHost.SettingsPath);
        JsonObject saved = JsonNode.Parse(text)?.AsObject() ?? [];

        // Assert (Then)
        Assert.AreEqual(
            SettingsSaveStatus.Saved,
            status,
            "The settings should be saved.");
        Assert.AreEqual(
            "green",
            (string?)saved["fontColour"],
            "The unknown key should be kept.");
        Assert.AreEqual(
            "dark",
            (string?)saved["theme"],
            "The changed setting should be written.");
        Assert.IsFalse(
            saved.ContainsKey("wordWrap"),
            "A setting back at its default should be left out.");
    }

    /// <summary>
    /// Unit test to verify that the PDF paper and margins are read by their words and saved by the same words.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_PdfSettings_RoundTripByTheirWords()
    {
        // Arrange (Given)
        this.WriteSettings("{ \"pdfPaper\": \"a5\", \"pdfMargins\": \"wide\" }");
        SettingsLoad load = this._store!.Load();

        // Act (When)
        await this._store.SaveAsync(Dark(load.Settings));
        string text = await this._fileSystem!.File.ReadAllTextAsync(SettingsTestHost.SettingsPath);
        JsonObject saved = JsonNode.Parse(text)?.AsObject() ?? [];

        // Assert (Then)
        Assert.AreEqual(PdfPaper.A5, load.Settings.PdfPaper, "The paper should be read by its word.");
        Assert.AreEqual(PdfMargins.Wide, load.Settings.PdfMargins, "The margins should be read by their word.");
        Assert.AreEqual("a5", (string?)saved["pdfPaper"], "The paper should be saved by its word.");
        Assert.AreEqual("wide", (string?)saved["pdfMargins"], "The margins should be saved by their word.");
    }

    /// <summary>
    /// Unit test to verify that the format of new files is read by its words and saved by the same words.
    /// </summary>
    /// <param name="word">The encoding's word.</param>
    /// <param name="encoding">The encoding.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    [DataRow("utf8bom", NewFileEncoding.Utf8WithByteOrderMark)]
    [DataRow("utf16le", NewFileEncoding.Utf16LittleEndian)]
    [DataRow("utf16be", NewFileEncoding.Utf16BigEndian)]
    public async Task SaveAsync_NewFileFormat_RoundTripsByItsWords(string word, NewFileEncoding encoding)
    {
        // Arrange (Given)
        this.WriteSettings("{ \"newFileEncoding\": \"" + word + "\", \"newFileLineEnding\": \"lf\" }");
        SettingsLoad load = this._store!.Load();

        // Act (When)
        await this._store.SaveAsync(Dark(load.Settings));
        string text = await this._fileSystem!.File.ReadAllTextAsync(SettingsTestHost.SettingsPath);
        JsonObject saved = JsonNode.Parse(text)?.AsObject() ?? [];

        // Assert (Then)
        Assert.AreEqual(encoding, load.Settings.NewFileEncoding, "The encoding should be read by its word.");
        Assert.AreEqual(
            NewFileLineEnding.LineFeed,
            load.Settings.NewFileLineEnding,
            "The line ending should be read by its word.");
        Assert.AreEqual(word, (string?)saved["newFileEncoding"], "The encoding should be saved by its word.");
        Assert.AreEqual("lf", (string?)saved["newFileLineEnding"], "The line ending should be saved by its word.");
    }

    /// <summary>
    /// Unit test to verify that a custom paper's size and custom margins are read from their objects, in millimetres,
    /// and saved as the same objects.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_CustomPdfSettings_RoundTripAsObjects()
    {
        // Arrange (Given)
        this.WriteSettings(
            "{ \"pdfPaper\": \"custom\", \"pdfMargins\": \"custom\", "
            + "\"pdfPaperSize\": { \"width\": 120, \"height\": 180.5 }, "
            + "\"pdfMarginSides\": { \"top\": 20, \"right\": 8, \"bottom\": 15, \"left\": 30 } }");
        SettingsLoad load = this._store!.Load();

        // Act (When)
        await this._store.SaveAsync(Dark(load.Settings));
        string text = await this._fileSystem!.File.ReadAllTextAsync(SettingsTestHost.SettingsPath);
        JsonObject saved = JsonNode.Parse(text)?.AsObject() ?? [];

        // Assert (Then)
        Assert.IsEmpty(load.Issues, "Every custom value should be usable.");
        Assert.AreEqual(new PdfPaperSize(120, 180.5), load.Settings.PdfPaperSize, "The size should be read.");
        Assert.AreEqual(
            new PdfMarginSides(20, 8, 15, 30),
            load.Settings.PdfMarginSides,
            "Each margin should be read by its side.");
        Assert.AreEqual(180.5, (double?)saved["pdfPaperSize"]?["height"], "The size should be saved as an object.");
        Assert.AreEqual(30, (double?)saved["pdfMarginSides"]?["left"], "The margins should be saved as an object.");
    }

    /// <summary>
    /// Unit test to verify that a custom paper or margins object that is incomplete, holds another key, or is out of
    /// range falls back to its default and is reported.
    /// </summary>
    /// <param name="key">The setting.</param>
    /// <param name="value">Its value, as JSON.</param>
    /// <param name="reason">What the report should say.</param>
    [TestMethod]
    [DataRow("pdfPaperSize", "{ \"width\": 120 }", "must be an object with the numbers width, height")]
    [DataRow("pdfPaperSize", "{ \"width\": 120, \"height\": 30 }", "is out of range")]
    [DataRow("pdfPaperSize", "\"a4\"", "must be an object")]
    [DataRow("pdfMarginSides", "{ \"top\": 5, \"right\": 5, \"bottom\": 5, \"left\": 60 }", "is out of range")]
    [DataRow("pdfMarginSides", "{ \"top\": 5, \"right\": 5, \"bottom\": 5, \"side\": 5 }", "must be an object")]
    public void Load_BadCustomPdfValue_FallsBack(string key, string value, string reason)
    {
        // Arrange (Given)
        this.WriteSettings("{ \"" + key + "\": " + value + " }");

        // Act (When)
        SettingsLoad load = this._store!.Load();

        // Assert (Then)
        Assert.AreEqual(AppSettings.Default, load.Settings, "The value should fall back to its default.");
        Assert.HasCount(1, load.Issues, "The key should be reported.");
        StringAssert.StartsWith(load.Issues[0].Reason, reason, "The report should say what is wrong.");
    }

    /// <summary>
    /// Unit test to verify that saved settings take effect at once: the store holds them and says they changed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [TestMethod]
    public async Task SaveAsync_Saved_RaisesChanged()
    {
        // Arrange (Given)
        ISettingsStore store = this._store!;
        int changes = 0;
        store.Changed += (_, _) => changes++;
        AppSettings dark = Dark(store.Current);

        // Act (When)
        await store.SaveAsync(dark);

        // Assert (Then)
        Assert.AreEqual(
            1,
            changes,
            "Saving should say the settings changed.");
        Assert.AreEqual(
            dark,
            store.Current,
            "The store should hold the saved settings.");
    }

    /// <summary>
    /// Unit test to verify that the schema lists exactly the keys Markpad reads, and that its defaults are Markpad's:
    /// a file holding every default reads as the default settings, with nothing to report.
    /// </summary>
    [TestMethod]
    public void Load_SchemaDefaults_AreTheDefaults()
    {
        // Arrange (Given)
        string schemaPath = Path.Combine(AppContext.BaseDirectory, "settings.schema.json");
        JsonNode? schema = JsonNode.Parse(File.ReadAllText(schemaPath));
        JsonObject properties = schema?["properties"]?.AsObject() ?? [];
        JsonObject defaults = [];
        foreach ((string key, JsonNode? property) in properties)
        {
            JsonNode? value = property?["default"];
            if (value is not null)
            {
                defaults[key] = value.DeepClone();
            }
        }

        this.WriteSettings(defaults.ToJsonString());

        // Act (When)
        SettingsLoad load = this._store!.Load();

        // Assert (Then)
        CollectionAssert.AreEquivalent(
            SettingKeys.Known.ToArray(),
            properties.Select(pair => pair.Key).ToArray(),
            "The schema should list every key Markpad reads, and no other.");
        Assert.IsEmpty(
            load.Issues,
            "Every default in the schema should be a value Markpad can use.");
        Assert.AreEqual(
            AppSettings.Default,
            load.Settings,
            "The schema's defaults should be Markpad's.");
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets settings like the given ones, with the dark theme.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <returns>The settings, dark.</returns>
    private static AppSettings Dark(AppSettings settings)
    {
        return new AppSettings
        {
            OpenMode = settings.OpenMode,
            NewTabMode = settings.NewTabMode,
            NewFileEncoding = settings.NewFileEncoding,
            NewFileLineEnding = settings.NewFileLineEnding,
            RestoreSession = settings.RestoreSession,
            Theme = ThemeChoice.Dark,
            AllowRemoteImages = settings.AllowRemoteImages,
            AttachmentFolder = settings.AttachmentFolder,
            EditorFontFamily = settings.EditorFontFamily,
            EditorFontSize = settings.EditorFontSize,
            LineNumbers = settings.LineNumbers,
            WordWrap = settings.WordWrap,
            CheckSpelling = settings.CheckSpelling,
            PreviewSizeThreshold = settings.PreviewSizeThreshold,
            CheckForUpdates = settings.CheckForUpdates,
            PdfPaper = settings.PdfPaper,
            PdfMargins = settings.PdfMargins,
            PdfPaperSize = settings.PdfPaperSize,
            PdfMarginSides = settings.PdfMarginSides,
        };
    }

    /// <summary>
    /// Writes the invented user's settings file.
    /// </summary>
    /// <param name="json">The file's text.</param>
    private void WriteSettings(string json)
    {
        this._fileSystem!.AddFile(SettingsTestHost.SettingsPath, new MockFileData(json));
    }

    #endregion Private Methods
}
