namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Services;

/// <summary>
/// The main window's state in Read mode: the document shown, its outline, and the notice bar. It routes page
/// messages to commands and decides nothing about the document: what a link is comes from the renderer.
/// </summary>
internal sealed partial class MainWindowViewModel : ObservableObject
{
    /// <summary>
    /// The app's name, which the window title ends with.
    /// </summary>
    private const string AppName = "Markpad";

    /// <summary>
    /// The one tab Read mode has. Tabs arrive in milestone 5.
    /// </summary>
    private static readonly TabId Tab = new TabId(1);

    /// <summary>
    /// Reads and renders documents.
    /// </summary>
    private readonly DocumentLoader _loader;

    /// <summary>
    /// The document page.
    /// </summary>
    private readonly IDocumentPage _page;

    /// <summary>
    /// The window's dialogs and Windows' handlers.
    /// </summary>
    private readonly IWindowServices _window;

    /// <summary>
    /// The document shown, or <see langword="null"/> before the first opens.
    /// </summary>
    private ShownDocument? _shown;

    /// <summary>
    /// The outline heading highlighted, the one the view is at or the one the user chose.
    /// </summary>
    private OutlineItemViewModel? _selectedHeading;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class.
    /// </summary>
    /// <param name="loader">Reads and renders documents.</param>
    /// <param name="page">The document page.</param>
    /// <param name="window">The window's dialogs and Windows' handlers.</param>
    public MainWindowViewModel(DocumentLoader loader, IDocumentPage page, IWindowServices window)
    {
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(window);
        this._loader = loader;
        this._page = page;
        this._window = window;
        this.Title = AppName;
        this.DocumentName = string.Empty;
        this.Notice = string.Empty;
        this.Outline = [];
        this._page.MessageReceived += this.OnPageMessage;
    }

    #endregion Constructors

    #region Properties

    /// <summary>
    /// Gets the window title: the file's name, then the app's. CommunityToolkit.Mvvm's source generator requires the
    /// partial property.
    /// </summary>
    [ObservableProperty]
    public partial string Title { get; private set; }

    /// <summary>
    /// Gets the shown file's name, for the window's own title bar, or an empty string when no document is open.
    /// </summary>
    [ObservableProperty]
    public partial string DocumentName { get; private set; }

    /// <summary>
    /// Gets the notice bar's message, or an empty string when there is none.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial string Notice { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the notice bar shows.
    /// </summary>
    public bool HasNotice => this.Notice.Length > 0;

    /// <summary>
    /// Gets the document's headings (PRD NAV-1).
    /// </summary>
    public ObservableCollection<OutlineItemViewModel> Outline { get; }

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
                _ = this._page.RevealAsync(Tab, value.Position);
            }
        }
    }

    #endregion Properties

    #region Public Methods

    /// <summary>
    /// Opens a file named on the command line, which may be relative to the current folder.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>A task that completes when the document is shown or the notice says why not.</returns>
    public async Task OpenPathAsync(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        DocumentLocation? location = ToLocation(path);
        if (location is null)
        {
            this.Notice = $"Markpad cannot open '{path}': it is not a file path.";
            return;
        }

        await this.OpenDocumentAsync(location.Value).ConfigureAwait(true);
    }

    /// <summary>
    /// Opens a document in place of the one shown.
    /// </summary>
    /// <param name="location">The file.</param>
    /// <returns>A task that completes when the document is shown or the notice says why not.</returns>
    public async Task OpenDocumentAsync(DocumentLocation location)
    {
        RenderedDocument? document = await this.LoadAsync(location).ConfigureAwait(true);
        if (document is null)
        {
            return;
        }

        DocumentVersion version = this._shown is null ? new DocumentVersion(0) : this._shown.Version.Next();
        this._shown = new ShownDocument { Location = location, Document = document, Version = version };
        this.DocumentName = Path.GetFileName(location.Value);
        this.Title = this.DocumentName + " - " + AppName;
        this.Notice = document.Outcome == RenderOutcome.NestedTooDeeply
            ? "This document nests too deeply to show. Markpad shows nothing rather than risk running out of memory."
            : string.Empty;
        this.ShowOutline(document.Outline);
        await this._page.ShowAsync(Tab, version, document.Body).ConfigureAwait(true);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads a path as a full file path.
    /// </summary>
    /// <param name="path">The path, full or relative to the current folder.</param>
    /// <returns>The location, or <see langword="null"/> when the text is not a path.</returns>
    private static DocumentLocation? ToLocation(string path)
    {
        try
        {
            return new DocumentLocation(Path.GetFullPath(path));
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
        catch (PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reads and renders a document, putting the reason in the notice bar when it cannot be read.
    /// </summary>
    /// <param name="location">The file.</param>
    /// <returns>The rendered document, or <see langword="null"/> when it cannot be read.</returns>
    private async Task<RenderedDocument?> LoadAsync(DocumentLocation location)
    {
        try
        {
            return await this._loader.LoadAsync(location).ConfigureAwait(true);
        }
        catch (IOException exception)
        {
            this.Notice = $"Markpad cannot open {location.Value}: {exception.Message}";
            return null;
        }
        catch (UnauthorizedAccessException exception)
        {
            this.Notice = $"Markpad cannot open {location.Value}: {exception.Message}";
            return null;
        }
    }

    /// <summary>
    /// Replaces the outline with a document's headings.
    /// </summary>
    /// <param name="headings">The headings.</param>
    private void ShowOutline(OutlineHeading[] headings)
    {
        this.SetProperty(ref this._selectedHeading, null, nameof(this.SelectedHeading));
        this.Outline.Clear();
        foreach (OutlineHeading heading in headings)
        {
            this.Outline.Add(new OutlineItemViewModel(heading));
        }
    }

    /// <summary>
    /// Highlights the heading the view is at: the last one that starts at or before the first block in view.
    /// </summary>
    /// <param name="from">The first block in view.</param>
    private void FollowView(SourceOffset from)
    {
        OutlineItemViewModel? heading = this.Outline.LastOrDefault(item => item.Position.Value <= from.Value);
        this.SetProperty(ref this._selectedHeading, heading, nameof(this.SelectedHeading));
    }

    /// <summary>
    /// Routes a message from the page.
    /// </summary>
    /// <param name="sender">The page.</param>
    /// <param name="message">The message.</param>
    private void OnPageMessage(object? sender, PageMessage message)
    {
        switch (message)
        {
            case LinkActivated link:
                _ = this.FollowLinkAsync(link.Address);
                break;
            case VisibleRange range:
                this.FollowView(range.From);
                break;
            case ShortcutPressed shortcut when shortcut.Command == ShortcutCommand.Open:
                this.OpenFileCommand.Execute(null);
                break;
        }
    }

    /// <summary>
    /// Does what a clicked link calls for, as the renderer resolved it (PRD NAV-3): a Markdown file opens here; a web
    /// address or another file opens outside Markpad once the user confirms it; a link to nothing says so.
    /// </summary>
    /// <param name="address">The link's address, as the page reported it.</param>
    /// <returns>A task that completes when the link has been followed or refused.</returns>
    private async Task FollowLinkAsync(LinkAddress address)
    {
        DocumentLink[] links = this._shown is null ? [] : this._shown.Document.Links;
        DocumentLink? link = links.FirstOrDefault(candidate => candidate.Address == address);
        switch (link?.Kind)
        {
            case LinkKind.Document when link.Path is { } path:
                await this.OpenDocumentAsync(new DocumentLocation(path.Value)).ConfigureAwait(true);
                break;
            case LinkKind.Web when link.WebAddress is { } webAddress:
                await this
                    .LaunchAsync(webAddress.AbsoluteUri, () => this._window.LaunchAsync(webAddress))
                    .ConfigureAwait(true);
                break;
            case LinkKind.File when link.Path is { } path:
                await this.LaunchAsync(path.Value, () => this._window.LaunchAsync(path)).ConfigureAwait(true);
                break;
            case LinkKind.Unresolved:
                this.Notice = $"The link's target was not found: {address.Value}";
                break;
            case null:
                this.Notice = $"Markpad cannot follow the link '{address.Value}'.";
                break;
        }
    }

    /// <summary>
    /// Opens a target outside Markpad once the user confirms it, and says so when Windows refuses it.
    /// </summary>
    /// <param name="target">The target, as the user sees it.</param>
    /// <param name="launch">Hands the target to Windows.</param>
    /// <returns>A task that completes when the target has been opened or refused.</returns>
    private async Task LaunchAsync(string target, Func<Task<bool>> launch)
    {
        if (!await this._window.ConfirmOpenAsync(target).ConfigureAwait(true))
        {
            return;
        }

        if (!await launch().ConfigureAwait(true))
        {
            this.Notice = $"Windows could not open {target}.";
        }
    }

    /// <summary>
    /// Asks for a Markdown file and opens it.
    /// </summary>
    /// <returns>A task that completes when the document is shown, or the user cancels.</returns>
    [RelayCommand]
    private async Task OpenFileAsync()
    {
        DocumentLocation? location = await this._window.PickDocumentAsync().ConfigureAwait(true);
        if (location is not null)
        {
            await this.OpenDocumentAsync(location.Value).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Hides the notice bar.
    /// </summary>
    [RelayCommand]
    private void DismissNotice()
    {
        this.Notice = string.Empty;
    }

    #endregion Private Methods
}
