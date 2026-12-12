namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The status bar under the page (PRD EDIT-9): the cursor's line and column, the words in the document and in the
/// selection, as the page reports them, and the encoding and line endings a save writes, from the workspace. Read
/// mode shows no cursor or selection, so it shows no line and column and only the document's word count. A YAML or
/// TOML tab with syntax problems shows how many (PRD PLAIN-7).
/// </summary>
internal sealed partial class StatusBarViewModel : ObservableObject
{
    /// <summary>
    /// The tab whose changes the bar follows: the selected one.
    /// </summary>
    private TabViewModel? _shown;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="StatusBarViewModel"/> class.
    /// </summary>
    /// <param name="tabs">The tab strip, whose selected tab the bar describes.</param>
    public StatusBarViewModel(TabStripViewModel tabs)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        tabs.SelectionChanged += (_, tab) => this.Follow(tab);
        this.Follow(tabs.SelectedTab);
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the cursor's line and column, as <c>Ln 3, Col 12</c>, or an empty string when there is none to show.
    /// CommunityToolkit.Mvvm's source generator requires the partial properties.
    /// </summary>
    [ObservableProperty]
    public partial string Position { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the word count, as <c>245 words</c>, or <c>12 of 245 words</c> while text is selected.
    /// </summary>
    [ObservableProperty]
    public partial string Words { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the encoding a save writes, as <c>UTF-8</c>.
    /// </summary>
    [ObservableProperty]
    public partial string EncodingName { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the line ending a save keeps and a new line gets: <c>CRLF</c>, <c>LF</c> or <c>CR</c>.
    /// </summary>
    [ObservableProperty]
    public partial string LineEndingName { get; private set; } = string.Empty;

    /// <summary>
    /// Gets how many syntax problems the selected YAML or TOML tab has, as <c>1 problem</c>, or an empty string when it
    /// has none or is not YAML or TOML.
    /// </summary>
    [ObservableProperty]
    public partial string Problems { get; private set; } = string.Empty;

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Shows the cursor and word counts the page reported, when they are the selected tab's.
    /// </summary>
    /// <param name="status">The page's report.</param>
    public void Show(StatusReported status)
    {
        ArgumentNullException.ThrowIfNull(status);
        if (this._shown is not { } tab || tab.Id != status.Tab)
        {
            return;
        }

        bool reading = tab.Snapshot.Mode == TabMode.Read;
        this.Position = reading ? string.Empty : PositionText(status.Cursor);
        this.Words = WordsText(status.Words, reading ? null : status.SelectedWords);
    }

    /// <summary>
    /// Shows how many syntax problems a check found, when they are the selected tab's.
    /// </summary>
    /// <param name="tab">The tab checked.</param>
    /// <param name="problems">The problems found.</param>
    public void ShowProblems(TabId tab, ImmutableArray<SyntaxProblem> problems)
    {
        if (this._shown?.Id != tab)
        {
            return;
        }

        this.Problems = problems.Length switch
        {
            0 => string.Empty,
            1 => "1 problem",
            _ => string.Create(CultureInfo.CurrentCulture, $"{problems.Length:N0} problems"),
        };
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Writes the cursor's place.
    /// </summary>
    /// <param name="cursor">The place.</param>
    /// <returns>The text.</returns>
    private static string PositionText(CursorPlace cursor)
    {
        return string.Create(CultureInfo.CurrentCulture, $"Ln {cursor.Line:N0}, Col {cursor.Column:N0}");
    }

    /// <summary>
    /// Writes the word counts.
    /// </summary>
    /// <param name="words">The words in the document.</param>
    /// <param name="selected">The words selected, or <see langword="null"/> when nothing is.</param>
    /// <returns>The text.</returns>
    private static string WordsText(WordCount words, WordCount? selected)
    {
        string total = words.Value == 1
            ? "1 word"
            : string.Create(CultureInfo.CurrentCulture, $"{words.Value:N0} words");
        return selected is { } part
            ? string.Create(CultureInfo.CurrentCulture, $"{part.Value:N0} of {total}")
            : total;
    }

    /// <summary>
    /// Names an encoding as editors do: UTF-8, with its byte-order mark when it has one, UTF-16 by its byte order,
    /// and any other code page by the name Windows gives it.
    /// </summary>
    /// <param name="format">The format a save writes.</param>
    /// <returns>The name.</returns>
    private static string EncodingText(TextFormat format)
    {
        CodePage page = format.Encoding;
        if (page == CodePage.Utf8)
        {
            return format.ByteOrderMark ? "UTF-8 with BOM" : "UTF-8";
        }

        if (page == CodePage.Utf16LittleEndian || page == CodePage.Utf16BigEndian)
        {
            return page == CodePage.Utf16LittleEndian ? "UTF-16 LE" : "UTF-16 BE";
        }

        Encoding? encoding = CodePagesEncodingProvider.Instance.GetEncoding(page.Value);
        return encoding?.EncodingName ?? string.Create(CultureInfo.CurrentCulture, $"Code page {page.Value}");
    }

    /// <summary>
    /// Names the line ending most lines have, which a new line gets too; a text with no line break yet gets CRLF.
    /// </summary>
    /// <param name="endings">The text's line endings.</param>
    /// <returns>The name.</returns>
    private static string LineEndingText(LineEndings endings)
    {
        return endings.Predominant switch
        {
            LineEnding.LineFeed => "LF",
            LineEnding.CarriageReturn => "CR",
            _ => "CRLF",
        };
    }

    /// <summary>
    /// Follows a newly selected tab: its counts wait for the page's next report, and its format shows at once.
    /// </summary>
    /// <param name="tab">The selected tab, or <see langword="null"/> when none is.</param>
    private void Follow(TabViewModel? tab)
    {
        if (this._shown is not null)
        {
            this._shown.PropertyChanged -= this.OnShownChanged;
        }

        this._shown = tab;
        this.Position = string.Empty;
        this.Words = string.Empty;
        this.Problems = string.Empty;
        if (tab is not null)
        {
            tab.PropertyChanged += this.OnShownChanged;
        }

        this.ShowFormat();
    }

    /// <summary>
    /// Shows the selected tab's format again when the workspace's snapshot of it changes.
    /// </summary>
    /// <param name="sender">The tab.</param>
    /// <param name="e">The property that changed.</param>
    private void OnShownChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TabViewModel.Snapshot))
        {
            this.ShowFormat();
        }
    }

    /// <summary>
    /// Shows the selected tab's encoding and line ending, and hides the cursor in Read mode.
    /// </summary>
    private void ShowFormat()
    {
        TabSnapshot? snapshot = this._shown?.Snapshot;
        TextFormat? format = snapshot?.Format;
        this.EncodingName = format is null ? string.Empty : EncodingText(format);
        this.LineEndingName = format is null ? string.Empty : LineEndingText(format.LineEndings);
        if (snapshot?.Mode == TabMode.Read)
        {
            this.Position = string.Empty;
        }

        if (snapshot?.Mode != TabMode.Yaml && snapshot?.Mode != TabMode.Toml)
        {
            this.Problems = string.Empty;
        }
    }

    #endregion Private Methods
}
