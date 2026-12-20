namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// The tab strip: the open tabs in order and the selected one (PRD TAB-1, TAB-2). Selecting a tab raises
/// <see cref="SelectionChanged"/>, which the window's view model answers by showing it. Dragging a tab moves it and
/// raises <see cref="Reordered"/>. Whenever a tab opens, closes or takes another file, every tab's breadcrumb is
/// written again, since a tab shows more folders while another has a file of the same name.
/// </summary>
internal sealed partial class TabStripViewModel : ObservableObject
{
    /// <summary>
    /// Whether a tab is being moved, during which the list may drop and restore the selection without it counting
    /// as a change.
    /// </summary>
    private bool _moving;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TabStripViewModel"/> class.
    /// </summary>
    public TabStripViewModel()
    {
        this.Tabs.CollectionChanged += (_, _) =>
        {
            this.OnPropertyChanged(nameof(this.HasTabs));
            this.ShowBreadcrumbs();
        };
    }

    #endregion Constructors

    #region Events

    /// <summary>
    /// Raised when another tab is selected, or none is when the last tab closes.
    /// </summary>
    public event EventHandler<TabViewModel?>? SelectionChanged;

    /// <summary>
    /// Raised when a tab has moved to another place in the strip.
    /// </summary>
    public event EventHandler? Reordered;

    #endregion Events

    #region Properties

    /// <summary>
    /// Gets the open tabs, in tab-strip order.
    /// </summary>
    public ObservableCollection<TabViewModel> Tabs { get; } = [];

    /// <summary>
    /// Gets a value indicating whether any tab is open; with none, the window shows the start screen.
    /// </summary>
    public bool HasTabs => this.Tabs.Count > 0;

    /// <summary>
    /// Gets or sets the selected tab. CommunityToolkit.Mvvm's source generator requires the partial property.
    /// </summary>
    [ObservableProperty]
    public partial TabViewModel? SelectedTab { get; set; }

    /// <summary>
    /// Gets the selected tab's file, or <see langword="null"/> for an untitled tab or none.
    /// </summary>
    public DocumentLocation? SelectedLocation =>
        this.SelectedTab?.Snapshot.Path is { } path ? new DocumentLocation(path.Value) : null;

    /// <summary>
    /// Gets or sets what shows a tab that another window holds: it selects the tab there and brings that window to the
    /// front, and tells whether it did. <see langword="null"/> while there is one window.
    /// </summary>
    public Func<TabId, bool>? ShowElsewhere { get; set; }

    /// <summary>
    /// Gets or sets what lists the numbers every window's untitled tabs show, so a new untitled tab takes a number no
    /// window shows. With none, the strip counts only its own.
    /// </summary>
    public Func<IEnumerable<int>>? UntitledEverywhere { get; set; }

    /// <summary>
    /// Gets the tab identifiers in tab-strip order, for the session store.
    /// </summary>
    public ImmutableArray<TabId> Order => this.Tabs.Select(tab => tab.Id).ToImmutableArray();

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Finds a tab in the strip.
    /// </summary>
    /// <param name="tab">The tab's identifier.</param>
    /// <returns>The tab, or <see langword="null"/> when it is not open.</returns>
    public TabViewModel? Find(TabId tab)
    {
        return this.Tabs.FirstOrDefault(item => item.Id == tab);
    }

    /// <summary>
    /// Adds a tab at the end of the strip. While it is untitled it shows the lowest number no other untitled tab
    /// shows, in any window, so the first is Untitled, the next Untitled 2, and a closed tab's number is used again.
    /// </summary>
    /// <param name="tab">The workspace's snapshot of the tab.</param>
    /// <returns>The tab.</returns>
    public TabViewModel Add(TabSnapshot tab)
    {
        return this.Add(tab, this.FreeUntitledNumber());
    }

    /// <summary>
    /// Adds a tab at the end of the strip that shows a given number while it is untitled: a tab moved from another
    /// window keeps the number it showed there.
    /// </summary>
    /// <param name="tab">The workspace's snapshot of the tab.</param>
    /// <param name="untitledNumber">The number, from 1.</param>
    /// <returns>The tab.</returns>
    public TabViewModel Add(TabSnapshot tab, int untitledNumber)
    {
        ArgumentNullException.ThrowIfNull(tab);
        TabViewModel item = new TabViewModel(tab, untitledNumber);
        this.Tabs.Add(item);
        return item;
    }

    /// <summary>
    /// Lists the numbers this strip's untitled tabs show.
    /// </summary>
    /// <returns>The numbers.</returns>
    public IEnumerable<int> UntitledNumbers()
    {
        return this.Tabs
            .Where(static tab => tab.Snapshot.Path is null)
            .Select(static tab => tab.UntitledNumber)
            .ToArray();
    }

    /// <summary>
    /// Adds a tab at the end of the strip if it is not there yet, and selects it. A tab another window holds, as when
    /// a file open there is opened again, is selected there instead.
    /// </summary>
    /// <param name="tab">The workspace's snapshot of the tab.</param>
    public void Select(TabSnapshot tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        TabViewModel? item = this.Find(tab.Id);
        if (item is null && this.ShowElsewhere?.Invoke(tab.Id) == true)
        {
            return;
        }

        this.SelectedTab = item ?? this.Add(tab);
    }

    /// <summary>
    /// Moves a tab to another place in the strip, keeping the selection as it was.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <param name="index">Its new place, clamped to the strip.</param>
    public void Move(TabViewModel tab, int index)
    {
        int from = this.Tabs.IndexOf(tab);
        int to = Math.Clamp(index, 0, this.Tabs.Count - 1);
        if (from < 0 || from == to)
        {
            return;
        }

        TabViewModel? selected = this.SelectedTab;
        this._moving = true;
        try
        {
            this.Tabs.Move(from, to);
            this.SelectedTab = selected;
        }
        finally
        {
            this._moving = false;
        }

        this.Reordered?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Shows a tab's latest snapshot, if it is open.
    /// </summary>
    /// <param name="tab">The snapshot.</param>
    /// <returns>The tab, or <see langword="null"/> when it is not open.</returns>
    public TabViewModel? Update(TabSnapshot tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        TabViewModel? item = this.Find(tab.Id);
        DocumentPath? before = item?.Snapshot.Path;
        item?.Update(tab);
        if (item is not null && before != tab.Path)
        {
            this.ShowBreadcrumbs();
        }

        return item;
    }

    /// <summary>
    /// Removes a closed tab. When it was selected, the tab after it is selected, or the one before at the end.
    /// </summary>
    /// <param name="tab">The tab.</param>
    public void Remove(TabViewModel tab)
    {
        int index = this.Tabs.IndexOf(tab);
        bool wasSelected = this.SelectedTab == tab;
        this.Tabs.Remove(tab);
        if (wasSelected)
        {
            this.SelectedTab = this.Tabs.Count == 0 ? null : this.Tabs[Math.Min(index, this.Tabs.Count - 1)];
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Finds the lowest number no untitled tab shows, in any window.
    /// </summary>
    /// <returns>The number, from 1.</returns>
    private int FreeUntitledNumber()
    {
        HashSet<int> taken = (this.UntitledEverywhere?.Invoke() ?? this.UntitledNumbers()).ToHashSet();
        int number = 1;
        while (taken.Contains(number))
        {
            number++;
        }

        return number;
    }

    /// <summary>
    /// Writes every tab's breadcrumb again.
    /// </summary>
    private void ShowBreadcrumbs()
    {
        ImmutableArray<ImmutableArray<FolderCrumb>> crumbs =
            Breadcrumbs.Write(this.Tabs.Select(static tab => tab.Snapshot.Path).ToList());
        foreach ((TabViewModel tab, ImmutableArray<FolderCrumb> crumb) in this.Tabs.Zip(crumbs))
        {
            tab.ShowBreadcrumb(crumb);
        }
    }

    /// <summary>
    /// Raises <see cref="SelectionChanged"/>. CommunityToolkit.Mvvm's source generator requires the partial method.
    /// </summary>
    /// <param name="value">The selected tab.</param>
    partial void OnSelectedTabChanged(TabViewModel? value)
    {
        if (!this._moving)
        {
            this.SelectionChanged?.Invoke(this, value);
        }
    }

    /// <summary>
    /// Selects the next tab, wrapping round to the first (PRD TAB-2).
    /// </summary>
    [RelayCommand]
    private void NextTab()
    {
        this.Step(1);
    }

    /// <summary>
    /// Selects the previous tab, wrapping round to the last (PRD TAB-2).
    /// </summary>
    [RelayCommand]
    private void PreviousTab()
    {
        this.Step(-1);
    }

    /// <summary>
    /// Moves the selection along the strip.
    /// </summary>
    /// <param name="step">One forward, or one back.</param>
    private void Step(int step)
    {
        if (this.Tabs.Count == 0)
        {
            return;
        }

        int index = this.SelectedTab is null ? 0 : this.Tabs.IndexOf(this.SelectedTab);
        this.SelectedTab = this.Tabs[(index + step + this.Tabs.Count) % this.Tabs.Count];
    }

    #endregion Private Methods
}
