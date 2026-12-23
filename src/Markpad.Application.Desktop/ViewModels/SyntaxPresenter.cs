namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Checks the selected YAML or TOML tab's syntax and hands the problems to the page, which underlines them, and to the
/// status bar, which counts them (PRD PLAIN-7). It checks at once when a tab is selected or the page starts again,
/// and 300 ms after the tab's text or mode last changed, so typing is never held up. The check runs off the
/// user-interface thread, and one that a newer change overtook is dropped. Saving is never refused for a problem.
/// When the status bar's count is clicked, the page lists the problems (PRD PLAIN-8).
/// </summary>
internal sealed class SyntaxPresenter
{
    /// <summary>
    /// How long the text must stay unchanged before it is checked.
    /// </summary>
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(300);

    /// <summary>
    /// The document page.
    /// </summary>
    private readonly IDocumentPage _page;

    /// <summary>
    /// Checks the text.
    /// </summary>
    private readonly ISyntaxChecker _checker;

    /// <summary>
    /// The status bar, which counts each tab's problems once the page has them.
    /// </summary>
    private readonly StatusBarViewModel _statusBar;

    /// <summary>
    /// The tab whose changes the presenter follows: the selected one.
    /// </summary>
    private TabViewModel? _shown;

    /// <summary>
    /// Cancels the pause before the next check, and drops a check a newer change overtook.
    /// </summary>
    private CancellationTokenSource _pause = new CancellationTokenSource();

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="SyntaxPresenter"/> class.
    /// </summary>
    /// <param name="tabs">The tab strip, whose selected tab is checked.</param>
    /// <param name="page">The document page.</param>
    /// <param name="checker">Checks the text.</param>
    /// <param name="statusBar">The status bar, which counts the problems and asks for their list.</param>
    public SyntaxPresenter(
        TabStripViewModel tabs,
        IDocumentPage page,
        ISyntaxChecker checker,
        StatusBarViewModel statusBar)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(checker);
        ArgumentNullException.ThrowIfNull(statusBar);
        this._page = page;
        this._checker = checker;
        this._statusBar = statusBar;
        tabs.SelectionChanged += (_, tab) => this.Follow(tab);
        page.MessageReceived += this.OnPageMessage;
        statusBar.ProblemListRequested += (_, tab) => page.ToggleProblemListAsync(tab);
        this.Follow(tabs.SelectedTab);
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Checks the selected tab now, when it shows YAML or TOML, and hands its problems to the page and the status bar.
    /// </summary>
    /// <returns>A task that completes when both have the problems, or at once when there is nothing to check.</returns>
    public async Task CheckAsync()
    {
        CancellationToken token = this._pause.Token;
        TabSnapshot? snapshot = this._shown?.Snapshot;
        if (snapshot?.Text is not SessionText text || FormatOf(snapshot.Mode) is not { } format)
        {
            return;
        }

        ImmutableArray<SyntaxProblem> problems = await Task
            .Run(() => this._checker.Check(format, text.Value), CancellationToken.None)
            .ConfigureAwait(true);
        if (token.IsCancellationRequested)
        {
            return;
        }

        await this._page.ShowProblemsAsync(snapshot.Id, snapshot.Version, problems).ConfigureAwait(true);
        this._statusBar.ShowProblems(snapshot.Id, problems);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets the format a mode shows.
    /// </summary>
    /// <param name="mode">The mode.</param>
    /// <returns>YAML or TOML, or <see langword="null"/> for a mode that is neither.</returns>
    private static DataFormat? FormatOf(TabMode mode)
    {
        return mode switch
        {
            TabMode.Yaml => DataFormat.Yaml,
            TabMode.Toml => DataFormat.Toml,
            _ => null,
        };
    }

    /// <summary>
    /// Follows a newly selected tab, and checks it at once.
    /// </summary>
    /// <param name="tab">The selected tab, or <see langword="null"/> when none is.</param>
    private void Follow(TabViewModel? tab)
    {
        if (this._shown is not null)
        {
            this._shown.PropertyChanged -= this.OnShownChanged;
        }

        this._shown = tab;
        if (tab is not null)
        {
            tab.PropertyChanged += this.OnShownChanged;
        }

        this.Schedule(TimeSpan.Zero);
    }

    /// <summary>
    /// Checks the selected tab again once its text or mode stops changing.
    /// </summary>
    /// <param name="sender">The tab.</param>
    /// <param name="e">The property that changed.</param>
    private void OnShownChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TabViewModel.Snapshot))
        {
            this.Schedule(Pause);
        }
    }

    /// <summary>
    /// Checks the selected tab at once after the page started again, since the page lost its underlines.
    /// </summary>
    /// <param name="sender">The page.</param>
    /// <param name="message">The message.</param>
    private void OnPageMessage(object? sender, PageMessage message)
    {
        if (message is PageRestarted)
        {
            this.Schedule(TimeSpan.Zero);
        }
    }

    /// <summary>
    /// Ends the pause before any check waiting, and starts another.
    /// </summary>
    /// <param name="delay">How long to wait before checking.</param>
    private void Schedule(TimeSpan delay)
    {
        this._pause.Cancel();
        this._pause.Dispose();
        this._pause = new CancellationTokenSource();
        _ = this.CheckAfterAsync(delay, this._pause.Token);
    }

    /// <summary>
    /// Waits, then checks, unless a newer change ended the wait first.
    /// </summary>
    /// <param name="delay">How long to wait.</param>
    /// <param name="token">The wait's token.</param>
    /// <returns>A task that completes when the check is done, or when the wait was ended.</returns>
    private async Task CheckAfterAsync(TimeSpan delay, CancellationToken token)
    {
        try
        {
            await Task.Delay(delay, token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        await this.CheckAsync().ConfigureAwait(true);
    }

    #endregion Private Methods
}
