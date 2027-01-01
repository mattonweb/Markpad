namespace Markpad.Application.Desktop.Pages;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.Bridge;
using Microsoft.Web.WebView2.Core;

/// <summary>
/// Route A (docs/SDD.md section 4.5): answers the page's requests through the native WebView2 object behind
/// Avalonia's WebView, because the WebView itself cannot answer a request with bytes. Windows only. It also takes the
/// page's dropped files, whose paths only the native object gives (PRD IMG-11).
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WebView2ResourceChannel
{
    /// <summary>
    /// Millimetres in an inch, the unit WebView2's print settings measure in.
    /// </summary>
    private const double MillimetresPerInch = 25.4;

    /// <summary>
    /// Answers each request.
    /// </summary>
    private readonly PageResourceServer _server;

    /// <summary>
    /// Logs a PDF WebView2 did not write.
    /// </summary>
    private readonly PageLog _log;

    /// <summary>
    /// The native WebView2 object, once attached, and the color scheme its page's <c>prefers-color-scheme</c> reports.
    /// </summary>
    private (CoreWebView2? Core, CoreWebView2PreferredColorScheme Scheme) _page =
        (null, CoreWebView2PreferredColorScheme.Auto);

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WebView2ResourceChannel"/> class.
    /// </summary>
    /// <param name="server">Answers each request.</param>
    /// <param name="log">Logs a PDF WebView2 did not write.</param>
    public WebView2ResourceChannel(PageResourceServer server, PageLog log)
    {
        ArgumentNullException.ThrowIfNull(server);
        ArgumentNullException.ThrowIfNull(log);
        this._server = server;
        this._log = log;
    }

    #endregion Constructors

    #region Events

    /// <summary>
    /// Raised when files are dropped on the page, with their paths: <see cref="FilesDropped"/> or
    /// <see cref="FilesOpened"/>.
    /// </summary>
    public event EventHandler<PageMessage>? Dropped;

    #endregion Events

    #region Public Methods

    /// <summary>
    /// Starts answering requests for a newly created WebView. Called on every <c>AdapterCreated</c>, since a new
    /// adapter has a new native object (spike 1).
    /// </summary>
    /// <param name="adapter">The event's arguments, which reach the native object.</param>
    /// <returns>Whether the WebView is WebView2, so this route works.</returns>
    public bool Attach(WebViewAdapterEventArgs adapter)
    {
        ArgumentNullException.ThrowIfNull(adapter);
        if (adapter.TryGetPlatformHandle() is not IWindowsWebView2PlatformHandle handle)
        {
            return false;
        }

        CoreWebView2 core = CoreWebView2.CreateFromComICoreWebView2(handle.CoreWebView2);
        foreach (string filter in PageAddresses.Filters)
        {
            core.AddWebResourceRequestedFilter(filter, CoreWebView2WebResourceContext.All);
        }

        core.WebResourceRequested += this.OnWebResourceRequested;
        core.NewWindowRequested += OnNewWindowRequested;
        core.WebMessageReceived += this.OnWebMessageReceived;
        core.Profile.PreferredColorScheme = this._page.Scheme;

        // The browser's own zoom would scale the page a second time and forget it; Markpad zooms the document itself.
        core.Settings.IsZoomControlEnabled = false;
        this._page = (core, this._page.Scheme);
        return true;
    }

    /// <summary>
    /// Sets the light or dark scheme the page follows, through <c>prefers-color-scheme</c> (PRD UI-1): the window's
    /// theme setting, or Windows' own for <see cref="ThemeChoice.System"/>.
    /// </summary>
    /// <param name="theme">The theme setting.</param>
    public void UseTheme(ThemeChoice theme)
    {
        CoreWebView2PreferredColorScheme scheme = theme switch
        {
            ThemeChoice.Light => CoreWebView2PreferredColorScheme.Light,
            ThemeChoice.Dark => CoreWebView2PreferredColorScheme.Dark,
            _ => CoreWebView2PreferredColorScheme.Auto,
        };
        this._page = (this._page.Core, scheme);
        if (this._page.Core is not null)
        {
            this._page.Core.Profile.PreferredColorScheme = scheme;
        }
    }

    /// <summary>
    /// Shows the print dialog with its preview of the page, as print media lays it out (PRD EXP-4). It returns at once;
    /// the dialog prints or closes by itself.
    /// </summary>
    /// <returns>Whether the page exists to print.</returns>
    public bool ShowPrintDialog()
    {
        if (this._page.Core is not CoreWebView2 core)
        {
            return false;
        }

        core.ShowPrintUI(CoreWebView2PrintDialogKind.Browser);
        return true;
    }

    /// <summary>
    /// Writes the page as PDF, as print media lays it out (PRD EXP-4): on the paper and with the margins the settings
    /// name, with backgrounds, and with the page's title, the date and the page numbers in the margins but not the
    /// page's address, which is Markpad's own.
    /// </summary>
    /// <param name="path">The PDF file to write.</param>
    /// <param name="page">The paper and margins.</param>
    /// <returns>Whether the file was written.</returns>
    public async Task<bool> PrintToPdfAsync(string path, PdfPageSetup page)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (this._page.Core is not CoreWebView2 core)
        {
            this._log.PdfFailed("the page's WebView2 is not attached.");
            return false;
        }

        CoreWebView2PrintSettings settings = core.Environment.CreatePrintSettings();
        settings.ShouldPrintBackgrounds = true;
        settings.ShouldPrintHeaderAndFooter = true;
        settings.FooterUri = string.Empty;
        settings.PageWidth = page.Width / MillimetresPerInch;
        settings.PageHeight = page.Height / MillimetresPerInch;
        settings.MarginTop = page.Margins.Top / MillimetresPerInch;
        settings.MarginRight = page.Margins.Right / MillimetresPerInch;
        settings.MarginBottom = page.Margins.Bottom / MillimetresPerInch;
        settings.MarginLeft = page.Margins.Left / MillimetresPerInch;

        try
        {
            if (await core.PrintToPdfAsync(path, settings).ConfigureAwait(true))
            {
                return true;
            }

            this._log.PdfFailed("WebView2 reported that it could not.");
            return false;
        }
        catch (Exception exception) when (exception is ArgumentException or COMException)
        {
            this._log.PdfFailed("WebView2 refused it.", exception);
            return false;
        }
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Refuses every new window: a link's target is opened by the host, never by the page (PRD NAV-3).
    /// </summary>
    /// <param name="sender">The WebView2 object.</param>
    /// <param name="e">The request.</param>
    private static void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
    }

    /// <summary>
    /// Takes a message the page sent with files beside it, as it does for a drop: WebView2 gives each file's path,
    /// which the page itself never sees. Every other message is Avalonia's to read.
    /// </summary>
    /// <param name="sender">The native WebView2 object.</param>
    /// <param name="e">The message.</param>
    private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        List<string> paths = e.AdditionalObjects?.OfType<CoreWebView2File>().Select(file => file.Path).ToList() ?? [];
        if (paths.Count > 0 && PageMessageReader.ReadDropped(e.TryGetWebMessageAsString(), paths) is { } dropped)
        {
            this.Dropped?.Invoke(this, dropped);
        }
    }

    /// <summary>
    /// Answers one request, on the UI thread, holding a deferral while an image opens.
    /// </summary>
    /// <param name="sender">The WebView2 object.</param>
    /// <param name="e">The request.</param>
    private async void OnWebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        if (sender is not CoreWebView2 core)
        {
            return;
        }

        using (e.GetDeferral())
        {
            e.Response = await this.RespondAsync(core.Environment, new Uri(e.Request.Uri)).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Builds the response to one request.
    /// </summary>
    /// <param name="environment">Creates responses.</param>
    /// <param name="address">The requested address.</param>
    /// <returns>The response: the content, or 404 when there is nothing at the address.</returns>
    private async Task<CoreWebView2WebResourceResponse> RespondAsync(CoreWebView2Environment environment, Uri address)
    {
        PageResponse? response = await this._server.RespondAsync(address).ConfigureAwait(true);
        return response is null
            ? environment.CreateWebResourceResponse(null, 404, "Not Found", string.Empty)
            : environment.CreateWebResourceResponse(
                response.Content,
                200,
                "OK",
                PageResourceServer.HeadersFor(response));
    }

    #endregion Private Methods
}
