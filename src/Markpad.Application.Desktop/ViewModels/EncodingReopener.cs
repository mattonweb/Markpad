namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Reads the selected tab's file again in the encoding chosen in the status bar's menu, for a file Markpad read in
/// the wrong one (PRD EDIT-16). Edits the reading would lose are asked about first, as closing the tab does; an
/// encoding only chosen for the next save is not, since reopening is the answer to the same garbled text.
/// </summary>
internal sealed class EncodingReopener
{
    /// <summary>
    /// Holds the tabs and their text.
    /// </summary>
    private readonly IWorkspace _workspace;

    /// <summary>
    /// Shows tabs on the page, which sends its last edits.
    /// </summary>
    private readonly TabPresenter _presenter;

    /// <summary>
    /// The window's commands, which ask about unsaved edits and show a tab again from its new text.
    /// </summary>
    private readonly TabCommandsViewModel _commands;

    /// <summary>
    /// The window's tab strip and notice bar.
    /// </summary>
    private readonly WindowBars _bars;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="EncodingReopener"/> class, and starts listening to the status bar.
    /// </summary>
    /// <param name="workspace">Holds the tabs and their text.</param>
    /// <param name="presenter">Shows tabs on the page.</param>
    /// <param name="commands">The window's commands.</param>
    /// <param name="bars">The window's tab strip and notice bar.</param>
    /// <param name="status">The status bar, whose menu asks for an encoding.</param>
    public EncodingReopener(
        IWorkspace workspace,
        TabPresenter presenter,
        TabCommandsViewModel commands,
        WindowBars bars,
        StatusBarViewModel status)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(presenter);
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(bars);
        ArgumentNullException.ThrowIfNull(status);
        this._workspace = workspace;
        this._presenter = presenter;
        this._commands = commands;
        this._bars = bars;
        status.ReopenRequested += this.OnReopenRequested;
    }

    #endregion Constructors

    #region Private Methods

    /// <summary>
    /// Starts reading the file again when the menu asks.
    /// </summary>
    /// <param name="sender">The status bar.</param>
    /// <param name="option">The encoding.</param>
    private void OnReopenRequested(object? sender, EncodingOption option)
    {
        _ = this.ReopenAsync(option);
    }

    /// <summary>
    /// Reads the selected tab's file in an encoding and shows its text, or says why it could not.
    /// </summary>
    /// <param name="option">The encoding.</param>
    /// <returns>A task that completes when the page has the text, or the user kept their edits.</returns>
    private async Task ReopenAsync(EncodingOption option)
    {
        if (this._bars.Tabs.SelectedTab is not { } tab || !await this.MayReplaceAsync(tab).ConfigureAwait(true))
        {
            return;
        }

        OpenOutcome outcome = await this._workspace.ReopenAsync(tab.Id, option.Encoding).ConfigureAwait(true);
        if (outcome.Tab is { } reopened)
        {
            await this._commands.ShowReplacedAsync(reopened).ConfigureAwait(true);
            return;
        }

        if (outcome.Status != OpenStatus.Opened && tab.Snapshot.Path is DocumentPath path)
        {
            this._bars.Notice.Show(Notices.Reopen(path, option.Name, outcome));
        }
    }

    /// <summary>
    /// Asks whether to save a tab's edits before its file's text replaces them, once the page has sent the last ones.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns><see langword="true"/> when nothing the user wants is lost.</returns>
    private async Task<bool> MayReplaceAsync(TabViewModel tab)
    {
        await this._presenter.FlushAsync(tab.Id).ConfigureAwait(true);
        bool edited = this._workspace.Tabs.Any(snapshot => snapshot.Id == tab.Id && snapshot.TextModified);
        return !edited || await this._commands.ConfirmCloseAsync(tab).ConfigureAwait(true);
    }

    #endregion Private Methods
}
