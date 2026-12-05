namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// One tab in the tab strip: its name, a dot when it has unsaved changes, and its full path as a tooltip (PRD TAB-1).
/// The workspace's snapshot is the tab's state; this only shows it.
/// </summary>
internal sealed partial class TabViewModel : ObservableObject
{
    /// <summary>
    /// What an untitled tab is called.
    /// </summary>
    private const string UntitledName = "Untitled";

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TabViewModel"/> class.
    /// </summary>
    /// <param name="tab">The workspace's snapshot of the tab.</param>
    public TabViewModel(TabSnapshot tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        this.Id = tab.Id;
        this.Snapshot = tab;
        this.Name = NameOf(tab);
        this.ToolTip = tab.Path?.Value ?? UntitledName;
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the tab's identifier.
    /// </summary>
    public TabId Id { get; }

    /// <summary>
    /// Gets the workspace's latest snapshot of the tab.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Modified))]
    [NotifyPropertyChangedFor(nameof(ModeLabel))]
    [NotifyPropertyChangedFor(nameof(SourceLabel))]
    [NotifyPropertyChangedFor(nameof(IsEditable))]
    [NotifyPropertyChangedFor(nameof(IsMarkdown))]
    public partial TabSnapshot Snapshot { get; private set; }

    /// <summary>
    /// Gets the tab's name: its file's name, or Untitled.
    /// </summary>
    [ObservableProperty]
    public partial string Name { get; private set; }

    /// <summary>
    /// Gets the tab's full path, or Untitled.
    /// </summary>
    [ObservableProperty]
    public partial string ToolTip { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the tab has unsaved changes.
    /// </summary>
    public bool Modified => this.Snapshot.Modified;

    /// <summary>
    /// Gets the label of the button that switches the tab between reading and editing.
    /// </summary>
    public string ModeLabel => this.Snapshot.Mode == TabMode.Read ? "Edit" : "Read";

    /// <summary>
    /// Gets the label of the button that switches the tab between Live Preview and its Markdown source.
    /// </summary>
    public string SourceLabel => this.Snapshot.Mode == TabMode.Source ? "Live Preview" : "Source";

    /// <summary>
    /// Gets a value indicating whether the tab holds Markdown, which switches between reading and editing and exports.
    /// </summary>
    public bool IsMarkdown => this.Snapshot.Mode != TabMode.PlainText;

    /// <summary>
    /// Gets a value indicating whether the tab edits Markdown, in Live Preview or Source mode, which the formatting
    /// toolbar acts on.
    /// </summary>
    public bool IsEditable => this.Snapshot.Mode is TabMode.LivePreview or TabMode.Source;

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Shows the workspace's latest snapshot of the tab.
    /// </summary>
    /// <param name="tab">The snapshot.</param>
    public void Update(TabSnapshot tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        this.Snapshot = tab;
        this.Name = NameOf(tab);
        this.ToolTip = tab.Path?.Value ?? UntitledName;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets a tab's name.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>Its file's name, or Untitled.</returns>
    private static string NameOf(TabSnapshot tab)
    {
        return tab.Path is DocumentPath path ? Path.GetFileName(path.Value) : UntitledName;
    }

    #endregion Private Methods
}
