namespace Markpad.Application.Desktop.Views;

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Styling;
using Markpad.Adapter.Documents.Contracts;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Adapter.Spelling.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Pages;
using Markpad.Application.Desktop.ViewModels;
using Markpad.Orchestrator.Workspace.Contracts;

/// <summary>
/// Hosts the WebView that shows the document page, and translates between bridge messages and the view model
/// (docs/SDD.md section 8). It loads the page once, keeps it on its own address, and decides nothing about the
/// document.
/// </summary>
internal sealed partial class DocumentView : UserControl, IDocumentPage
{
    /// <summary>
    /// How long the page has to lay out the print copy. A long document with many diagrams takes seconds; a page that
    /// takes longer has stopped answering.
    /// </summary>
    private static readonly TimeSpan PrintTimeout = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Answers the page's requests, on Windows. Set by <see cref="Start"/>.
    /// </summary>
    private WebView2ResourceChannel? _channel;

    /// <summary>
    /// Answers the page's requests, on Linux. Set by <see cref="Start"/>.
    /// </summary>
    private WebKitResourceChannel? _linuxChannel;

    /// <summary>
    /// Prints the page, writes it as PDF and sets its theme, on Linux. Set once the native WebView exists.
    /// </summary>
    private WebKitPage? _linuxPage;

    /// <summary>
    /// Completes when the page reports it is ready; replaced when the page has to load again.
    /// </summary>
    private TaskCompletionSource _ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Whether the page is loading again after its process ended, so its next readiness is a restart.
    /// </summary>
    private bool _restarting;

    /// <summary>
    /// The script that hands the page the user's editor settings, sent again each time the page is ready.
    /// </summary>
    private string? _preferences;

    /// <summary>
    /// The script that hands the page the zoom level, sent again each time the page is ready.
    /// </summary>
    private string? _zoom;

    /// <summary>
    /// Lists the emoji shortcodes the editor suggests, sent to the page each time it is ready. Set by
    /// <see cref="Start"/>.
    /// </summary>
    private IEmojiCatalog? _emoji;

    /// <summary>
    /// Logs the page's script errors and the WebView's failures. Set by <see cref="Start"/>.
    /// </summary>
    private PageLog? _log;

    /// <summary>
    /// Completes when the page answers the latest <c>print</c> message.
    /// </summary>
    private TaskCompletionSource? _printReady;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentView"/> class.
    /// </summary>
    public DocumentView()
    {
        this.InitializeComponent();
    }

    #endregion Constructors

    #region Events

    /// <inheritdoc/>
    public event EventHandler<PageMessage>? MessageReceived;

    #endregion Events

    #region Public Methods

    /// <summary>
    /// Starts the WebView: the page loads once the native WebView exists and the channel can answer its requests.
    /// </summary>
    /// <param name="server">Answers the page's requests.</param>
    /// <param name="emoji">Lists the emoji shortcodes the editor suggests.</param>
    /// <param name="log">Logs the page's script errors and the WebView's failures.</param>
    public void Start(PageResourceServer server, IEmojiCatalog emoji, PageLog log)
    {
        ArgumentNullException.ThrowIfNull(server);
        ArgumentNullException.ThrowIfNull(emoji);
        ArgumentNullException.ThrowIfNull(log);
        this._emoji = emoji;
        this._log = log;
        if (OperatingSystem.IsWindows())
        {
            this._channel = new WebView2ResourceChannel(server, log);
            this._channel.Dropped += (_, dropped) => this.MessageReceived?.Invoke(this, dropped);
        }

        if (OperatingSystem.IsLinux())
        {
            this._linuxChannel = new WebKitResourceChannel(server, new GtkThread());
            this.ActualThemeVariantChanged += this.OnThemeChanged;
        }

        PagePolicy.Apply(this.Web);
        this.Web.AdapterCreated += this.OnAdapterCreated;
        this.Web.WebMessageReceived += this.OnWebMessageReceived;
        this.Web.ProcessTerminated += this.OnProcessTerminated;
    }

    /// <summary>
    /// Applies the settings the page uses: its light or dark scheme, and the editor's line numbers, wrapping and font.
    /// A page not ready yet gets them when it is.
    /// </summary>
    /// <param name="settings">The settings in effect.</param>
    public void ApplySettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (OperatingSystem.IsWindows())
        {
            this._channel?.UseTheme(settings.Theme);
        }

        this._preferences = HostMessageWriter.Preferences(settings);
        if (this._ready.Task.IsCompleted)
        {
            _ = this.Web.InvokeScript(this._preferences);
        }
    }

    /// <summary>
    /// Draws the document at a zoom level (PRD PLAIN-4, NAV-4). A page not ready yet gets it when it is.
    /// </summary>
    /// <param name="zoom">The level.</param>
    public void ApplyZoom(ZoomLevel zoom)
    {
        this._zoom = HostMessageWriter.Zoom(zoom);
        if (this._ready.Task.IsCompleted)
        {
            _ = this.Web.InvokeScript(this._zoom);
        }
    }

    /// <summary>
    /// Tells the page that Ctrl went down or up while the window's own controls have the keyboard, which the page does
    /// not see, so pressing it with the pointer still over a link shows the link's preview.
    /// </summary>
    /// <param name="down">Whether Ctrl went down.</param>
    public void PressCtrl(bool down)
    {
        if (this._ready.Task.IsCompleted)
        {
            _ = this.Web.InvokeScript(HostMessageWriter.Ctrl(down));
        }
    }

    /// <summary>
    /// Moves the keyboard focus into the page, so typing goes to the document, as it does after Ctrl+Tab.
    /// </summary>
    public void FocusPage()
    {
        this.Web.Focus();
    }

    /// <inheritdoc/>
    public async Task ShowAsync(TabId tab, DocumentVersion version, HtmlFragment body)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.Rendered(tab, version, body)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task ShowMapAsync(TabId tab, TextVersion version, LivePreviewMap map)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.LivePreviewMap(tab, version, map)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task ShowProblemsAsync(TabId tab, TextVersion version, ImmutableArray<SyntaxProblem> problems)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.Problems(tab, version, problems)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task ToggleProblemListAsync(TabId tab)
    {
        // The status bar's button took focus, so focusing the WebView again moves the native focus back into the page.
        this.Web.Focus();
        await this.RunWhenReadyAsync(EditMessageWriter.ProblemList(tab)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task ShowHeadingsAsync(TabId tab, OutlineHeading[] headings)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.Headings(tab, headings)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task RevealAsync(TabId tab, SourceOffset position)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.Reveal(tab, position)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task ShowLinkPreviewAsync(PreviewRequest request, LinkPreview? preview)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.LinkPreview(request, preview)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task ShowSpellingAsync(SpellingRequest request, SpellingAdvice advice)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.Spelling(request, advice)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task ShowMisspelledAsync(SpellingRequest request, ImmutableArray<SpelledWord> misspelled)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.MisspelledWords(request, misspelled)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task LoadAsync(TabSnapshot tab, PageMode mode, EditHistory? history)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.Load(tab, mode, history)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task SelectAsync(TabId tab, PageMode mode)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.Select(tab, mode)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task RunCommandAsync(TabId tab, FormatCommand command)
    {
        // The toolbar's button took focus, so focusing the WebView again moves the native focus back into the page.
        this.Web.Focus();
        await this.RunWhenReadyAsync(EditMessageWriter.Command(tab, command)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task InsertTableAsync(TabId tab, TableSize size)
    {
        // The size picker's flyout took focus, so focusing the WebView again moves the native focus back into the page.
        this.Web.Focus();
        await this.RunWhenReadyAsync(EditMessageWriter.Table(tab, size)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task InsertTextAsync(TabId tab, string text)
    {
        await this.RunWhenReadyAsync(EditMessageWriter.InsertText(tab, text)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task InsertBlocksAsync(TabId tab, string text)
    {
        await this.RunWhenReadyAsync(EditMessageWriter.InsertBlocks(tab, text)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task InsertImageAsync(TabId tab, string markdown)
    {
        await this.RunWhenReadyAsync(EditMessageWriter.InsertImage(tab, markdown)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task CloseAsync(TabId tab)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.Close(tab)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task FlushAsync(TabId tab, bool withHistory)
    {
        string script = withHistory ? HistoryMessageWriter.Flush(tab) : HostMessageWriter.Flush(tab);
        await this.RunWhenReadyAsync(script).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task<bool> PrepareToPrintAsync(string title, HtmlFragment body)
    {
        return await this.PrepareCopyAsync(PrintMessageWriter.Print(title, body)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task<bool> PrepareToPrintTextAsync(string title, string text)
    {
        return await this.PrepareCopyAsync(PrintMessageWriter.PrintText(title, text)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task CopyRichTextAsync(HtmlFragment body)
    {
        await this.RunWhenReadyAsync(PrintMessageWriter.CopyRichText(body)).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public bool ShowPrintDialog()
    {
        if (OperatingSystem.IsLinux() && this._linuxPage is not null)
        {
            this._linuxPage.ShowPrintDialog();
            return true;
        }

        return OperatingSystem.IsWindows() && this._channel is not null && this._channel.ShowPrintDialog();
    }

    /// <inheritdoc/>
    public async Task<bool> PrintToPdfAsync(DocumentPath target, PdfPageSetup page)
    {
        if (OperatingSystem.IsLinux() && this._linuxPage is not null)
        {
            return await this._linuxPage.PrintToPdfAsync(target.Value, page).ConfigureAwait(true);
        }

        if (!OperatingSystem.IsWindows() || this._channel is null)
        {
            return false;
        }

        return await this._channel.PrintToPdfAsync(target.Value, page).ConfigureAwait(true);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Attaches the channel to the new native WebView, then loads the page.
    /// </summary>
    /// <param name="sender">The WebView.</param>
    /// <param name="e">The new adapter.</param>
    private async void OnAdapterCreated(object? sender, WebViewAdapterEventArgs e)
    {
        if (OperatingSystem.IsWindows() && this._channel is not null && this._channel.Attach(e))
        {
            this.Web.Navigate(PageAddresses.DocumentPage);
        }

        if (OperatingSystem.IsLinux() && this._linuxChannel is not null)
        {
            await this.AttachLinuxAsync(this._linuxChannel, e).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Registers the page's scheme with the new native WebKitGTK view and gives the page the window's theme, then
    /// loads the page.
    /// </summary>
    /// <param name="channel">Answers the page's requests.</param>
    /// <param name="adapter">The new adapter.</param>
    /// <returns>A task that completes when the page has started loading.</returns>
    [SupportedOSPlatform("linux")]
    private async Task AttachLinuxAsync(WebKitResourceChannel channel, WebViewAdapterEventArgs adapter)
    {
        this._linuxPage = await channel.AttachAsync(adapter, this._log!).ConfigureAwait(true);
        if (this._linuxPage is null)
        {
            return;
        }

        await this._linuxPage.UseThemeAsync(this.ActualThemeVariant).ConfigureAwait(true);
        this.Web.Navigate(PageAddresses.DocumentPage);
    }

    /// <summary>
    /// Gives the page the window's theme when it changes, on Linux, where WebKit follows GTK rather than Markpad's
    /// setting (PRD UI-1).
    /// </summary>
    /// <param name="sender">The view.</param>
    /// <param name="e">Unused.</param>
    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (OperatingSystem.IsLinux() && this._linuxPage is not null)
        {
            _ = this._linuxPage.UseThemeAsync(this.ActualThemeVariant);
        }
    }

    /// <summary>
    /// Reads a message from the page: readiness is handled here, and reported as a restart when the page loaded again,
    /// and so is the print copy's; everything else goes to the view model.
    /// </summary>
    /// <param name="sender">The WebView.</param>
    /// <param name="e">The message.</param>
    private void OnWebMessageReceived(object? sender, WebMessageReceivedEventArgs e)
    {
        PageMessage? message = PageMessageReader.Read(e.Body ?? string.Empty);
        if (message is PageErrorReported error)
        {
            this._log?.ScriptFailed(error);
            return;
        }

        if (message is PrintReady)
        {
            this._printReady?.TrySetResult();
            return;
        }

        if (message is PageReady)
        {
            string? emoji = this._emoji is null ? null : HostMessageWriter.Emoji(this._emoji.List());
            string?[] waiting = [this._preferences, this._zoom, emoji];
            foreach (string script in waiting.OfType<string>())
            {
                _ = this.Web.InvokeScript(script);
            }

            this._ready.TrySetResult();
            message = this._restarting ? new PageRestarted() : null;
            this._restarting = false;
        }

        if (message is not null)
        {
            this.MessageReceived?.Invoke(this, message);
        }
    }

    /// <summary>
    /// Loads the page again after its process ends. Once it is ready the view model sends the selected tab again; the
    /// workspace holds every tab's text, so at most the last 50 ms of typing is lost (docs/SDD.md section 5.3).
    /// </summary>
    /// <param name="sender">The WebView.</param>
    /// <param name="e">Why the process ended.</param>
    private void OnProcessTerminated(object? sender, WebViewProcessTerminatedEventArgs e)
    {
        this._log?.ProcessEnded();
        this._ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        this._restarting = true;
        this.Web.Navigate(PageAddresses.DocumentPage);
    }

    /// <summary>
    /// Sends the page a document for its print copy and waits until the page says the copy is ready.
    /// </summary>
    /// <param name="script">The script that delivers the document.</param>
    /// <returns>
    /// <see langword="true"/> when the copy is ready; <see langword="false"/> when the page did not answer.
    /// </returns>
    private async Task<bool> PrepareCopyAsync(string script)
    {
        TaskCompletionSource printReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        this._printReady = printReady;
        await this.RunWhenReadyAsync(script).ConfigureAwait(true);
        try
        {
            await printReady.Task.WaitAsync(PrintTimeout).ConfigureAwait(true);
            return true;
        }
        catch (TimeoutException)
        {
            this._log?.PrintCopyNotReady(PrintTimeout);
            return false;
        }
    }

    /// <summary>
    /// Runs a message's script in the page once the page is ready.
    /// </summary>
    /// <param name="script">The script, from <see cref="HostMessageWriter"/>.</param>
    /// <returns>A task that completes when the script has run.</returns>
    private async Task RunWhenReadyAsync(string script)
    {
        await this._ready.Task.ConfigureAwait(true);
        await this.Web.InvokeScript(script).ConfigureAwait(true);
    }

    #endregion Private Methods
}
