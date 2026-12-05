namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Markpad.Adapter.Markdown.Contracts;

/// <summary>
/// The selected tab's outline: its headings, with the one the view is at highlighted (PRD NAV-1).
/// </summary>
internal sealed class OutlineViewModel : ObservableObject
{
    /// <summary>
    /// Scrolls the selected tab to a heading the user chose.
    /// </summary>
    private readonly Action<SourceOffset> _reveal;

    /// <summary>
    /// The heading highlighted, the one the view is at or the one the user chose.
    /// </summary>
    private OutlineItemViewModel? _selectedHeading;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="OutlineViewModel"/> class.
    /// </summary>
    /// <param name="reveal">Scrolls the selected tab to a heading the user chose.</param>
    public OutlineViewModel(Action<SourceOffset> reveal)
    {
        ArgumentNullException.ThrowIfNull(reveal);
        this._reveal = reveal;
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the headings.
    /// </summary>
    public ObservableCollection<OutlineItemViewModel> Headings { get; } = [];

    /// <summary>
    /// Gets or sets the highlighted heading. The view sets it when the user chooses a heading, which scrolls the page
    /// to it; the page's scrolling moves it without scrolling back.
    /// </summary>
    public OutlineItemViewModel? SelectedHeading
    {
        get => this._selectedHeading;
        set
        {
            if (this.SetProperty(ref this._selectedHeading, value) && value is not null)
            {
                this._reveal(value.Position);
            }
        }
    }

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Replaces the outline with a document's headings.
    /// </summary>
    /// <param name="headings">The headings.</param>
    public void Show(OutlineHeading[] headings)
    {
        ArgumentNullException.ThrowIfNull(headings);
        this.SetProperty(ref this._selectedHeading, null, nameof(this.SelectedHeading));
        this.Headings.Clear();
        foreach (OutlineHeading heading in headings)
        {
            this.Headings.Add(new OutlineItemViewModel(heading));
        }
    }

    /// <summary>
    /// Highlights the heading the view is at: the last one that starts at or before the first block in view.
    /// </summary>
    /// <param name="from">The first block in view.</param>
    public void FollowView(SourceOffset from)
    {
        OutlineItemViewModel? heading = this.Headings.LastOrDefault(item => item.Position.Value <= from.Value);
        this.SetProperty(ref this._selectedHeading, heading, nameof(this.SelectedHeading));
    }

    #endregion Public Methods
}
