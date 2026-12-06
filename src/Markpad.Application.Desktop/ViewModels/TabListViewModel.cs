namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

/// <summary>
/// The tab list behind the chevron at the right of the title bar, as Obsidian has: every open tab, to select one
/// when there are more than the strip can show, and Close all.
/// </summary>
internal sealed partial class TabListViewModel : ObservableObject
{
    /// <summary>
    /// The tab strip whose tabs the list shows and selects.
    /// </summary>
    private readonly TabStripViewModel _strip;

    /// <summary>
    /// Closes a tab, asking first when it has unsaved changes; the tab stays open when the user keeps it.
    /// </summary>
    private readonly Func<TabViewModel, Task> _close;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TabListViewModel"/> class.
    /// </summary>
    /// <param name="strip">The tab strip whose tabs the list shows and selects.</param>
    /// <param name="close">Closes a tab, asking first when it has unsaved changes.</param>
    public TabListViewModel(TabStripViewModel strip, Func<TabViewModel, Task> close)
    {
        ArgumentNullException.ThrowIfNull(strip);
        ArgumentNullException.ThrowIfNull(close);
        this._strip = strip;
        this._close = close;
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the open tabs, in tab-strip order.
    /// </summary>
    public ObservableCollection<TabViewModel> Tabs => this._strip.Tabs;

    /// <summary>
    /// Gets the selected tab, which the list marks with a check.
    /// </summary>
    public TabViewModel? SelectedTab => this._strip.SelectedTab;

    #endregion Properties

    #region Private Methods

    /// <summary>
    /// Selects a tab from the list.
    /// </summary>
    /// <param name="tab">The tab.</param>
    [RelayCommand]
    private void SelectTab(TabViewModel? tab)
    {
        if (tab is not null && this._strip.Tabs.Contains(tab))
        {
            this._strip.SelectedTab = tab;
        }
    }

    /// <summary>
    /// Closes every tab, the selected one last so the page does not show each tab in turn. A tab with unsaved
    /// changes is selected while it is asked about, so the user sees which one it is; when the user keeps one, the
    /// rest stay open too.
    /// </summary>
    /// <returns>A task that completes when every tab is closed or the user kept one.</returns>
    [RelayCommand]
    private async Task CloseAllAsync()
    {
        TabViewModel? selected = this._strip.SelectedTab;
        TabViewModel[] closing = this._strip.Tabs
            .Where(tab => tab != selected)
            .Append(selected)
            .OfType<TabViewModel>()
            .ToArray();
        foreach (TabViewModel tab in closing)
        {
            if (!await this.CloseAsync(tab).ConfigureAwait(true))
            {
                return;
            }
        }
    }

    /// <summary>
    /// Closes one tab, selecting it first when it has unsaved changes.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns><see langword="true"/> when the tab closed; <see langword="false"/> when the user kept it.</returns>
    private async Task<bool> CloseAsync(TabViewModel tab)
    {
        if (tab.Modified)
        {
            this._strip.SelectedTab = tab;
        }

        await this._close(tab).ConfigureAwait(true);
        return !this._strip.Tabs.Contains(tab);
    }

    #endregion Private Methods
}
