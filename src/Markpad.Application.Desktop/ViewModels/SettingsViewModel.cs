namespace Markpad.Application.Desktop.ViewModels;

using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Markpad.Adapter.Settings.Contracts;

/// <summary>
/// The settings window's state: the common settings, as the window edits them (PRD UI-2). The rest stay as the file
/// has them. CommunityToolkit.Mvvm's source generator requires the partial properties, which the window binds both
/// ways.
/// </summary>
internal sealed partial class SettingsViewModel : ObservableObject
{
    /// <summary>
    /// The settings the window opened with, which keep the values it does not show.
    /// </summary>
    private readonly AppSettings _original;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsViewModel"/> class.
    /// </summary>
    /// <param name="settings">The settings in effect.</param>
    public SettingsViewModel(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        this._original = settings;
        this.ThemeIndex = (int)settings.Theme;
        this.OpenModeIndex = (int)settings.OpenMode;
        this.NewTabIndex = (int)settings.NewTabMode;
        this.NewFileEncodingIndex = (int)settings.NewFileEncoding;
        this.NewFileLineEndingIndex = (int)settings.NewFileLineEnding;
        this.RestoreSession = settings.RestoreSession;
        this.AllowRemoteImages = settings.AllowRemoteImages;
        this.LineNumbers = settings.LineNumbers;
        this.WordWrap = settings.WordWrap;
        this.CheckSpelling = settings.CheckSpelling;
        this.FontFamily = settings.EditorFontFamily.Value;
        this.FontSize = settings.EditorFontSize.Pixels;
        this.AttachmentFolder = settings.AttachmentFolder.Value.Replace('\\', '/');
        this.CheckForUpdates = settings.CheckForUpdates;
        this.PdfPaperIndex = (int)settings.PdfPaper;
        this.PdfMarginsIndex = (int)settings.PdfMargins;
        this.PaperWidth = (decimal)settings.PdfPaperSize.Width;
        this.PaperHeight = (decimal)settings.PdfPaperSize.Height;
        this.MarginTop = (decimal)settings.PdfMarginSides.Top;
        this.MarginRight = (decimal)settings.PdfMarginSides.Right;
        this.MarginBottom = (decimal)settings.PdfMarginSides.Bottom;
        this.MarginLeft = (decimal)settings.PdfMarginSides.Left;
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets or sets the theme, as the choice's place in the list: system, light, dark.
    /// </summary>
    [ObservableProperty]
    public partial int ThemeIndex { get; set; }

    /// <summary>
    /// Gets or sets the mode Markdown opens in, as its place in the list: Live Preview, Read, Source.
    /// </summary>
    [ObservableProperty]
    public partial int OpenModeIndex { get; set; }

    /// <summary>
    /// Gets or sets what a new tab holds, as its place in the list: Markdown, plain text.
    /// </summary>
    [ObservableProperty]
    public partial int NewTabIndex { get; set; }

    /// <summary>
    /// Gets or sets the encoding a new file is saved in, as its place in the list: UTF-8, UTF-8 with BOM, UTF-16 LE,
    /// UTF-16 BE.
    /// </summary>
    [ObservableProperty]
    public partial int NewFileEncodingIndex { get; set; }

    /// <summary>
    /// Gets or sets how the lines of a new file end, as its place in the list: CRLF, LF.
    /// </summary>
    [ObservableProperty]
    public partial int NewFileLineEndingIndex { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether tabs are kept across restarts.
    /// </summary>
    [ObservableProperty]
    public partial bool RestoreSession { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether images on the web load.
    /// </summary>
    [ObservableProperty]
    public partial bool AllowRemoteImages { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the editor shows line numbers.
    /// </summary>
    [ObservableProperty]
    public partial bool LineNumbers { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the editor wraps long lines.
    /// </summary>
    [ObservableProperty]
    public partial bool WordWrap { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the editor checks spelling.
    /// </summary>
    [ObservableProperty]
    public partial bool CheckSpelling { get; set; }

    /// <summary>
    /// Gets a value indicating whether Markpad can check spelling here: on Windows, whose spell checker it uses.
    /// </summary>
    public bool SpellingAvailable { get; } = OperatingSystem.IsWindows();

    /// <summary>
    /// Gets or sets the editor's font list, or an empty string for its own font.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    public partial string FontFamily { get; set; }

    /// <summary>
    /// Gets or sets the editor's font size, as the number box holds it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    public partial decimal? FontSize { get; set; }

    /// <summary>
    /// Gets or sets the folder pasted images go in, beside the document.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    public partial string AttachmentFolder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether Markpad looks for a new version by itself.
    /// </summary>
    [ObservableProperty]
    public partial bool CheckForUpdates { get; set; }

    /// <summary>
    /// Gets or sets the paper a PDF is laid out on, as its place in the list: automatic, A4, Letter, Legal, A5, A3,
    /// B5, Tabloid, custom.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCustomPaper), nameof(Problem), nameof(CanSave))]
    public partial int PdfPaperIndex { get; set; }

    /// <summary>
    /// Gets or sets the margins around a PDF's pages, as their place in the list: normal, narrow, wide, custom.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCustomMargins), nameof(Problem), nameof(CanSave))]
    public partial int PdfMarginsIndex { get; set; }

    /// <summary>
    /// Gets a value indicating whether the PDF's paper is custom, so the window shows its width and height.
    /// </summary>
    public bool IsCustomPaper => this.PdfPaperIndex == (int)PdfPaper.Custom;

    /// <summary>
    /// Gets a value indicating whether the PDF's margins are custom, so the window shows each side's.
    /// </summary>
    public bool IsCustomMargins => this.PdfMarginsIndex == (int)PdfMargins.Custom;

    /// <summary>
    /// Gets or sets a custom paper's width in millimetres, as the number box holds it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    public partial decimal? PaperWidth { get; set; }

    /// <summary>
    /// Gets or sets a custom paper's height in millimetres, as the number box holds it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    public partial decimal? PaperHeight { get; set; }

    /// <summary>
    /// Gets or sets the custom top margin in millimetres, as the number box holds it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    public partial decimal? MarginTop { get; set; }

    /// <summary>
    /// Gets or sets the custom right margin in millimetres, as the number box holds it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    public partial decimal? MarginRight { get; set; }

    /// <summary>
    /// Gets or sets the custom bottom margin in millimetres, as the number box holds it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    public partial decimal? MarginBottom { get; set; }

    /// <summary>
    /// Gets or sets the custom left margin in millimetres, as the number box holds it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    public partial decimal? MarginLeft { get; set; }

    /// <summary>
    /// Gets what keeps the settings from being saved, or an empty string when they can be.
    /// </summary>
    public string Problem
    {
        get
        {
            if (!TryCreate(() => _ = new EditorFontFamily(this.FontFamily)))
            {
                return "The editor font must be a list of font names, such as 'Cascadia Code', monospace.";
            }

            if (!TryCreate(() => _ = new EditorFontSize(WholeSize(this.FontSize))))
            {
                return $"The font size must be from {EditorFontSize.Smallest} to {EditorFontSize.Largest}.";
            }

            if (!TryCreate(() => _ = new AttachmentFolderName(this.AttachmentFolder)))
            {
                return "The images folder must be a folder inside the document's folder, such as assets.";
            }

            if (this.IsCustomPaper && !TryCreate(() => _ = this.PaperSize()))
            {
                return $"The paper's width and height must be from {PdfPaperSize.Smallest} to "
                    + $"{PdfPaperSize.Largest} mm.";
            }

            return !this.IsCustomMargins || TryCreate(() => _ = this.MarginSides())
                ? string.Empty
                : $"Each margin must be from 0 to {PdfMarginSides.Widest} mm.";
        }
    }

    /// <summary>
    /// Gets a value indicating whether the settings can be saved.
    /// </summary>
    public bool CanSave => this.Problem.Length == 0;

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Builds the settings the window holds.
    /// </summary>
    /// <returns>The settings, or <see langword="null"/> when <see cref="Problem"/> says why they cannot be.</returns>
    public AppSettings? Build()
    {
        if (!this.CanSave)
        {
            return null;
        }

        OpenMode openMode = (OpenMode)this.OpenModeIndex;
        NewFileEncoding encoding = (NewFileEncoding)this.NewFileEncodingIndex;
        NewFileLineEnding ending = (NewFileLineEnding)this.NewFileLineEndingIndex;
        ThemeChoice theme = (ThemeChoice)this.ThemeIndex;
        PdfPaper paper = (PdfPaper)this.PdfPaperIndex;
        PdfMargins margins = (PdfMargins)this.PdfMarginsIndex;
        return new AppSettings
        {
            OpenMode = Enum.IsDefined(openMode) ? openMode : this._original.OpenMode,
            NewTabMode = this.NewTabIndex == 1 ? NewTabMode.Plain : NewTabMode.Markdown,
            NewFileEncoding = Enum.IsDefined(encoding) ? encoding : this._original.NewFileEncoding,
            NewFileLineEnding = Enum.IsDefined(ending) ? ending : this._original.NewFileLineEnding,
            RestoreSession = this.RestoreSession,
            Theme = Enum.IsDefined(theme) ? theme : this._original.Theme,
            AllowRemoteImages = this.AllowRemoteImages,
            AttachmentFolder = new AttachmentFolderName(this.AttachmentFolder),
            EditorFontFamily = new EditorFontFamily(this.FontFamily),
            EditorFontSize = new EditorFontSize(WholeSize(this.FontSize)),
            LineNumbers = this.LineNumbers,
            WordWrap = this.WordWrap,
            CheckSpelling = this.CheckSpelling,
            PreviewSizeThreshold = this._original.PreviewSizeThreshold,
            CheckForUpdates = this.CheckForUpdates,
            PdfPaper = Enum.IsDefined(paper) ? paper : this._original.PdfPaper,
            PdfMargins = Enum.IsDefined(margins) ? margins : this._original.PdfMargins,
            PdfPaperSize = this.IsCustomPaper ? this.PaperSize() : this._original.PdfPaperSize,
            PdfMarginSides = this.IsCustomMargins ? this.MarginSides() : this._original.PdfMarginSides,
        };
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets the font size as a whole number of pixels; an empty box gives zero, which no size accepts.
    /// </summary>
    /// <param name="size">The number box's value.</param>
    /// <returns>The size.</returns>
    private static int WholeSize(decimal? size)
    {
        return size is null ? 0 : (int)Math.Clamp(Math.Round(size.Value), 0, int.MaxValue);
    }

    /// <summary>
    /// Gets a number box's millimetres; an empty box gives a value no measure accepts.
    /// </summary>
    /// <param name="box">The number box's value.</param>
    /// <returns>The millimetres.</returns>
    private static double Millimetres(decimal? box)
    {
        return box is { } value ? (double)value : double.NaN;
    }

    /// <summary>
    /// Gets whether a setting's value type accepts what the window holds.
    /// </summary>
    /// <param name="create">Makes the value; it throws <see cref="ArgumentException"/> for one it refuses.</param>
    /// <returns><see langword="true"/> when it accepts it.</returns>
    private static bool TryCreate(Action create)
    {
        try
        {
            create();
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>
    /// Makes the custom paper's size from its number boxes.
    /// </summary>
    /// <returns>The size.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A box is empty or out of range.</exception>
    private PdfPaperSize PaperSize()
    {
        return new PdfPaperSize(Millimetres(this.PaperWidth), Millimetres(this.PaperHeight));
    }

    /// <summary>
    /// Makes the custom margins from their number boxes.
    /// </summary>
    /// <returns>The margins.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A box is empty or out of range.</exception>
    private PdfMarginSides MarginSides()
    {
        return new PdfMarginSides(
            Millimetres(this.MarginTop),
            Millimetres(this.MarginRight),
            Millimetres(this.MarginBottom),
            Millimetres(this.MarginLeft));
    }

    #endregion Private Methods
}
