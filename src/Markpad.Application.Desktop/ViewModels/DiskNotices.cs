namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Shows in one window the changes the workspace makes to a tab after its file changed on disk: the new text after a
/// silent reload, or the notice bar (PRD SAVE-5). Every window hears every change; one about a tab another window
/// holds changes nothing here.
/// </summary>
internal sealed class DiskNotices
{
    /// <summary>
    /// The window's commands, which show a tab again from its new text.
    /// </summary>
    private readonly TabCommandsViewModel _commands;

    /// <summary>
    /// The window's tab strip and notice bar.
    /// </summary>
    private readonly WindowBars _bars;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DiskNotices"/> class, and starts listening to the workspace.
    /// </summary>
    /// <param name="workspace">The workspace, which reports the changes.</param>
    /// <param name="commands">The window's commands.</param>
    /// <param name="bars">The window's tab strip and notice bar.</param>
    public DiskNotices(IWorkspace workspace, TabCommandsViewModel commands, WindowBars bars)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(bars);
        this._commands = commands;
        this._bars = bars;
        workspace.Noticed += this.OnWorkspaceNotice;
    }

    #endregion Constructors

    #region Private Methods

    /// <summary>
    /// Hands a change the workspace made to a tab's file to the user-interface thread.
    /// </summary>
    /// <param name="sender">The workspace.</param>
    /// <param name="e">The change.</param>
    private void OnWorkspaceNotice(object? sender, TabNoticeEventArgs e)
    {
        Dispatcher.UIThread.Post(() => _ = this.ApplyNoticeAsync(e));
    }

    /// <summary>
    /// Shows a change the workspace made to a tab after its file changed on disk.
    /// </summary>
    /// <param name="e">The change.</param>
    /// <returns>A task that completes when the window shows it.</returns>
    private async Task ApplyNoticeAsync(TabNoticeEventArgs e)
    {
        if (e.Kind == NoticeKind.Reloaded)
        {
            await this._commands.ShowReplacedAsync(e.Tab).ConfigureAwait(true);
            return;
        }

        TabViewModel? item = this._bars.Tabs.Update(e.Tab);
        if (item is not null && item == this._bars.Tabs.SelectedTab)
        {
            this._bars.Notice.ShowDisk(e.Tab);
        }
    }

    #endregion Private Methods
}
