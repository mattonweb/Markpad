namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The status bar under the page (PRD EDIT-9): the cursor's line and column, the words in the document and in the
/// selection, as the page reports them, and the encoding and line endings a save writes, from the workspace. Read
/// mode shows no cursor or selection, so it shows no line and column and only the document's word count. A YAML or
/// TOML tab with syntax problems shows how many (PRD PLAIN-7), as a button that lists them (PRD PLAIN-8).
/// The encoding and line endings are menus that change what the next save writes (PRD EDIT-10), and the encoding's also
/// reads the file again in another (PRD EDIT-16).
/// </summary>
internal sealed partial class StatusBarViewModel : ObservableObject
{
    /// <summary>
    /// The tab strip, which shows a tab's new format and its modified dot.
    /// </summary>
    private readonly TabStripViewModel _tabs;

    /// <summary>
    /// Changes the format a tab's next save writes, in the workspace.
    /// </summary>
    private readonly Func<TabId, FormatChoice, TabSnapshot?> _changeFormat;

    /// <summary>
    /// The tab whose changes the bar follows: the selected one.
    /// </summary>
    private TabViewModel? _shown;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="StatusBarViewModel"/> class.
    /// </summary>
    /// <param name="tabs">The tab strip, whose selected tab the bar describes.</param>
    /// <param name="changeFormat">Changes the format a tab's next save writes: the workspace's.</param>
    public StatusBarViewModel(TabStripViewModel tabs, Func<TabId, FormatChoice, TabSnapshot?> changeFormat)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(changeFormat);
        this._tabs = tabs;
        this._changeFormat = changeFormat;
        tabs.SelectionChanged += (_, tab) => this.Follow(tab);
        this.Follow(tabs.SelectedTab);
    }

    #endregion Constructors

    #region Events

    /// <summary>
    /// Raised when the user chooses an encoding to read the selected tab's file in again.
    /// </summary>
    public event EventHandler<EncodingOption>? ReopenRequested;

    /// <summary>
    /// Raised when the user clicks the count of problems, with the selected tab, to list them.
    /// </summary>
    public event EventHandler<TabId>? ProblemListRequested;

    #endregion Events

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

    /// <summary>
    /// Gets a value indicating whether the selected tab has line breaks whose endings the menu can change. A text
    /// with none has nothing to change; its first new line gets CRLF.
    /// </summary>
    [ObservableProperty]
    public partial bool CanChangeLineEndings { get; private set; }

    /// <summary>
    /// Gets the selected tab's format, which the menus mark as chosen, or <see langword="null"/> when no tab is
    /// selected or it is not loaded.
    /// </summary>
    public TextFormat? Format => this._shown?.Snapshot.Format;

    /// <summary>
    /// Gets the encoding the selected tab's file was last read or saved in, which the menu marks among those to
    /// reopen it with, or <see langword="null"/> when there is no file to reopen.
    /// </summary>
    public CodePage? FileEncoding => this._shown?.Snapshot.FileEncoding;

    /// <summary>
    /// Gets the ending every line of the selected tab has, which the line-endings menu marks, or
    /// <see langword="null"/> when its lines end in more than one way or it has none.
    /// </summary>
    public LineEnding? UniformLineEnding
    {
        get
        {
            ImmutableArray<LineEndingRun>? runs = this.Format?.LineEndings.Runs;
            return runs?.Length == 1 ? runs.Value[0].Ending : null;
        }
    }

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

    /// <summary>
    /// Lists the encodings the selected tab can be saved in, for the encoding menu.
    /// </summary>
    /// <returns>The options, in the menu's order.</returns>
    public ImmutableArray<EncodingOption> EncodingOptions()
    {
        return TextFormats.EncodingOptions(this.Format, SystemCodePage());
    }

    /// <summary>
    /// Lists the encodings the selected tab's file can be read in again, for the encoding menu.
    /// </summary>
    /// <returns>The options, in the menu's order.</returns>
    public ImmutableArray<EncodingOption> ReopenOptions()
    {
        return TextFormats.ReopenOptions(this.FileEncoding, SystemCodePage());
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets the system's code page, such as 1252 on English Windows.
    /// </summary>
    /// <returns>The code page.</returns>
    private static CodePage SystemCodePage()
    {
        return new CodePage(CultureInfo.CurrentCulture.TextInfo.ANSICodePage);
    }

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
    /// Saves the selected tab in an encoding from the menu from now on (PRD EDIT-10). Its line endings stay.
    /// </summary>
    /// <param name="option">The encoding chosen.</param>
    [RelayCommand]
    private void ChooseEncoding(EncodingOption? option)
    {
        if (option is not null && this.Format is { } format && !option.Matches(format))
        {
            this.ChangeFormat(new FormatChoice { Encoding = option.Encoding, ByteOrderMark = option.ByteOrderMark });
        }
    }

    /// <summary>
    /// Asks the window to read the selected tab's file again in an encoding from the menu (PRD EDIT-16).
    /// </summary>
    /// <param name="option">The encoding chosen.</param>
    [RelayCommand]
    private void Reopen(EncodingOption? option)
    {
        if (option is not null && this.FileEncoding is not null)
        {
            this.ReopenRequested?.Invoke(this, option);
        }
    }

    /// <summary>
    /// Asks for the list of the selected tab's syntax problems (PRD PLAIN-8).
    /// </summary>
    [RelayCommand]
    private void ListProblems()
    {
        if (this._shown is { } tab && this.Problems.Length > 0)
        {
            this.ProblemListRequested?.Invoke(this, tab.Id);
        }
    }

    /// <summary>
    /// Ends every line of the selected tab the same way from now on (PRD EDIT-10). Its encoding stays.
    /// </summary>
    /// <param name="ending">The ending chosen.</param>
    [RelayCommand]
    private void ChooseLineEnding(LineEnding ending)
    {
        if (this.Format is { } format && this.UniformLineEnding != ending)
        {
            this.ChangeFormat(new FormatChoice
            {
                Encoding = format.Encoding,
                ByteOrderMark = format.ByteOrderMark,
                LineEnding = ending,
            });
        }
    }

    /// <summary>
    /// Changes the selected tab's format in the workspace and shows the result: the bar's new names and the tab's
    /// modified dot.
    /// </summary>
    /// <param name="choice">The format chosen.</param>
    private void ChangeFormat(FormatChoice choice)
    {
        if (this._shown is { } tab && this._changeFormat(tab.Id, choice) is { } snapshot)
        {
            this._tabs.Update(snapshot);
        }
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
        this.EncodingName = format is null
            ? string.Empty
            : TextFormats.EncodingName(format.Encoding, format.ByteOrderMark);
        this.LineEndingName = format is null ? string.Empty : TextFormats.LineEndingName(format.LineEndings);
        this.CanChangeLineEndings = format?.LineEndings.Breaks.Value > 0;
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
