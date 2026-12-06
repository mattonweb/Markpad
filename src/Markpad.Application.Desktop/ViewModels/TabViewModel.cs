namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// One tab in the tab strip: its name, a dot when it has unsaved changes, and its full path as a tooltip (PRD TAB-1).
/// The workspace's snapshot is the tab's state; this only shows it. An untitled tab is told apart by its number:
/// Untitled, Untitled 2 and on.
/// </summary>
internal sealed partial class TabViewModel : ObservableObject
{
    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="TabViewModel"/> class.
    /// </summary>
    /// <param name="tab">The workspace's snapshot of the tab.</param>
    /// <param name="untitledNumber">The number the tab shows while it is untitled, from 1.</param>
    public TabViewModel(TabSnapshot tab, int untitledNumber)
    {
        ArgumentNullException.ThrowIfNull(tab);
        ArgumentOutOfRangeException.ThrowIfLessThan(untitledNumber, 1);
        this.Id = tab.Id;
        this.UntitledNumber = untitledNumber;
        this.UntitledName = untitledNumber == 1
            ? "Untitled"
            : "Untitled " + untitledNumber.ToString(CultureInfo.CurrentCulture);
        this.Snapshot = tab;
        this.Name = this.NameOf(tab);
        this.ToolTip = tab.Path?.Value ?? this.UntitledName;
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the tab's identifier.
    /// </summary>
    public TabId Id { get; }

    /// <summary>
    /// Gets the number the tab shows while it is untitled.
    /// </summary>
    public int UntitledNumber { get; }

    /// <summary>
    /// Gets what the tab is called while it is untitled, which Save As and Export suggest as a file name.
    /// </summary>
    public string UntitledName { get; }

    /// <summary>
    /// Gets the workspace's latest snapshot of the tab.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Modified))]
    [NotifyPropertyChangedFor(nameof(ModeGlyph))]
    [NotifyPropertyChangedFor(nameof(ModeTip))]
    [NotifyPropertyChangedFor(nameof(SourceLabel))]
    [NotifyPropertyChangedFor(nameof(IsEditable))]
    [NotifyPropertyChangedFor(nameof(IsMarkdown))]
    [NotifyPropertyChangedFor(nameof(Title))]
    public partial TabSnapshot Snapshot { get; private set; }

    /// <summary>
    /// Gets the tab's name: its file's name, or its untitled name.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    public partial string Name { get; private set; }

    /// <summary>
    /// Gets the tab's full path, or its untitled name.
    /// </summary>
    [ObservableProperty]
    public partial string ToolTip { get; private set; }

    /// <summary>
    /// Gets the folders the document bar shows before the title, as <c>skills / review / </c>, or an empty string for
    /// an untitled tab. The tab strip works them out, since how many show depends on the other tabs.
    /// </summary>
    [ObservableProperty]
    public partial string Breadcrumb { get; private set; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the tab has unsaved changes.
    /// </summary>
    public bool Modified => this.Snapshot.Modified;

    /// <summary>
    /// Gets the title the document bar shows: a Markdown file's name without its extension, as Obsidian shows a
    /// note, or a plain-text file's whole name.
    /// </summary>
    public string Title => this.IsMarkdown ? Path.GetFileNameWithoutExtension(this.Name) : this.Name;

    /// <summary>
    /// Gets the Segoe Fluent Icons glyph of the button that switches the tab between reading and editing: a pencil
    /// while it reads, which edits, and a book while it edits, which reads.
    /// </summary>
    public string ModeGlyph => this.Snapshot.Mode == TabMode.Read ? "" : "";

    /// <summary>
    /// Gets the tooltip, and the accessible name, of the button that switches the tab between reading and editing.
    /// </summary>
    public string ModeTip => this.Snapshot.Mode == TabMode.Read ? "Edit (Ctrl+E)" : "Read (Ctrl+E)";

    /// <summary>
    /// Gets the label of the document menu's item that switches the tab between Live Preview and its Markdown source.
    /// </summary>
    public string SourceLabel => this.Snapshot.Mode == TabMode.Source ? "_Live Preview" : "_Source mode";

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
        this.Name = this.NameOf(tab);
        this.ToolTip = tab.Path?.Value ?? this.UntitledName;
    }

    /// <summary>
    /// Shows the folders the document bar shows before the title.
    /// </summary>
    /// <param name="breadcrumb">The folders, as <see cref="Breadcrumbs"/> writes them.</param>
    public void ShowBreadcrumb(string breadcrumb)
    {
        ArgumentNullException.ThrowIfNull(breadcrumb);
        this.Breadcrumb = breadcrumb;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Gets a tab's name.
    /// </summary>
    /// <param name="tab">The tab.</param>
    /// <returns>Its file's name, or its untitled name.</returns>
    private string NameOf(TabSnapshot tab)
    {
        return tab.Path is DocumentPath path ? Path.GetFileName(path.Value) : this.UntitledName;
    }

    #endregion Private Methods
}
