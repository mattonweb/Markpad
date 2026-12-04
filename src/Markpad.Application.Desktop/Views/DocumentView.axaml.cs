namespace Markpad.Application.Desktop.Views;

using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Bridge;
using Markpad.Application.Desktop.Pages;
using Markpad.Application.Desktop.ViewModels;

/// <summary>
/// Hosts the WebView that shows the document page, and translates between bridge messages and the view model
/// (docs/SDD.md section 8). It loads the page once, keeps it on its own address, and decides nothing about the
/// document.
/// </summary>
internal sealed partial class DocumentView : UserControl, IDocumentPage
{
    /// <summary>
    /// Answers the page's requests, on Windows. Set by <see cref="Start"/>.
    /// </summary>
    private WebView2ResourceChannel? _channel;

    /// <summary>
    /// Completes when the page reports it is ready; replaced when the page has to load again.
    /// </summary>
    private TaskCompletionSource _ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// The last rendered HTML sent, sent again if the page has to load again.
    /// </summary>
    private string? _lastShown;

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
    public void Start(PageResourceServer server)
    {
        ArgumentNullException.ThrowIfNull(server);
        if (OperatingSystem.IsWindows())
        {
            this._channel = new WebView2ResourceChannel(server);
        }

        this.Web.EnvironmentRequested += OnEnvironmentRequested;
        this.Web.AdapterCreated += this.OnAdapterCreated;
        this.Web.NavigationStarted += OnNavigationStarted;
        this.Web.NewWindowRequested += OnNewWindowRequested;
        this.Web.WebMessageReceived += this.OnWebMessageReceived;
        this.Web.ProcessTerminated += this.OnProcessTerminated;
    }

    /// <inheritdoc/>
    public async Task ShowAsync(TabId tab, DocumentVersion version, HtmlFragment body)
    {
        string script = HostMessageWriter.Rendered(tab, version, body);
        this._lastShown = script;
        await this.RunWhenReadyAsync(script).ConfigureAwait(true);
    }

    /// <inheritdoc/>
    public async Task RevealAsync(TabId tab, SourceOffset position)
    {
        await this.RunWhenReadyAsync(HostMessageWriter.Reveal(tab, position)).ConfigureAwait(true);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Keeps WebView2's profile in Markpad's own folder under the user's local application data, never beside the
    /// program, which a per-user install may not let it write.
    /// </summary>
    /// <param name="sender">The WebView.</param>
    /// <param name="e">The environment's options.</param>
    private static void OnEnvironmentRequested(object? sender, WebViewEnvironmentRequestedEventArgs e)
    {
        if (e is WindowsWebView2EnvironmentRequestedEventArgs windows)
        {
            string localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            windows.UserDataFolder = Path.Combine(localData, "Markpad", "WebView2");
        }

#if DEBUG
        e.EnableDevTools = true;
#endif
    }

    /// <summary>
    /// Cancels every navigation but to the page itself: links are the host's to open (docs/SDD.md section 4.3).
    /// </summary>
    /// <param name="sender">The WebView.</param>
    /// <param name="e">The navigation.</param>
    private static void OnNavigationStarted(object? sender, WebViewNavigationStartingEventArgs e)
    {
        e.Cancel = e.Request != PageAddresses.DocumentPage;
    }

    /// <summary>
    /// Refuses every new window the page asks for.
    /// </summary>
    /// <param name="sender">The WebView.</param>
    /// <param name="e">The request.</param>
    private static void OnNewWindowRequested(object? sender, WebViewNewWindowRequestedEventArgs e)
    {
        e.Handled = true;
    }

    /// <summary>
    /// Attaches the channel to the new native WebView, then loads the page.
    /// </summary>
    /// <param name="sender">The WebView.</param>
    /// <param name="e">The new adapter.</param>
    private void OnAdapterCreated(object? sender, WebViewAdapterEventArgs e)
    {
        if (OperatingSystem.IsWindows() && this._channel is not null && this._channel.Attach(e))
        {
            this.Web.Navigate(PageAddresses.DocumentPage);
        }
    }

    /// <summary>
    /// Reads a message from the page: readiness is handled here, everything else goes to the view model.
    /// </summary>
    /// <param name="sender">The WebView.</param>
    /// <param name="e">The message.</param>
    private void OnWebMessageReceived(object? sender, WebMessageReceivedEventArgs e)
    {
        PageMessage? message = PageMessageReader.Read(e.Body ?? string.Empty);
        if (message is PageReady)
        {
            this._ready.TrySetResult();
            return;
        }

        if (message is not null)
        {
            this.MessageReceived?.Invoke(this, message);
        }
    }

    /// <summary>
    /// Loads the page again after its process ends, and shows the last document again once it is ready.
    /// </summary>
    /// <param name="sender">The WebView.</param>
    /// <param name="e">Why the process ended.</param>
    private void OnProcessTerminated(object? sender, WebViewProcessTerminatedEventArgs e)
    {
        this._ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        this.Web.Navigate(PageAddresses.DocumentPage);
        if (this._lastShown is not null)
        {
            _ = this.RunWhenReadyAsync(this._lastShown);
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
