namespace Markpad.Application.Desktop.Pages;

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform;

/// <summary>
/// The Linux route (docs/SDD.md section 4.5): Avalonia's WebView cannot answer a request with bytes, and WebKit will
/// not intercept https addresses, so the page, its files and the document's images are served from a
/// <c>markpad:</c> scheme registered on the native WebKitGTK view. Each address maps to the https address
/// <see cref="PageResourceServer"/> answers on Windows, so both routes serve exactly the same files. WebKit asks
/// for each on GTK's thread, and the scheme is registered there.
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed class WebKitResourceChannel
{
    /// <summary>
    /// The scheme the page is served from.
    /// </summary>
    public const string Scheme = "markpad";

    /// <summary>
    /// The web contexts the scheme is registered with, touched only on GTK's thread: WebKit refuses a second
    /// registration, and a view that is made again can share its context with the one before.
    /// </summary>
    private readonly HashSet<IntPtr> _contexts = [];

    /// <summary>
    /// Answers the page's requests, as on Windows.
    /// </summary>
    private readonly PageResourceServer _server;

    /// <summary>
    /// Runs the registration on GTK's thread.
    /// </summary>
    private readonly GtkThread _gtk;

    /// <summary>
    /// Answers each request; kept in a field so the delegate WebKit calls is not collected.
    /// </summary>
    private readonly WebKitNative.SchemeRequestCallback _callback;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WebKitResourceChannel"/> class.
    /// </summary>
    /// <param name="server">Answers the page's requests.</param>
    /// <param name="gtk">Runs the registration on GTK's thread.</param>
    public WebKitResourceChannel(PageResourceServer server, GtkThread gtk)
    {
        ArgumentNullException.ThrowIfNull(server);
        ArgumentNullException.ThrowIfNull(gtk);
        this._server = server;
        this._gtk = gtk;
        this._callback = this.OnSchemeRequest;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Registers the scheme with a new native WebKitGTK view, before the page loads.
    /// </summary>
    /// <param name="adapter">The WebView's new adapter.</param>
    /// <param name="log">Logs a PDF the view did not write.</param>
    /// <returns>
    /// The view's print, PDF and theme calls once the scheme is registered, so the page can load; or
    /// <see langword="null"/> when the view is not WebKitGTK.
    /// </returns>
    public async Task<WebKitPage?> AttachAsync(WebViewAdapterEventArgs adapter, PageLog log)
    {
        ArgumentNullException.ThrowIfNull(adapter);
        ArgumentNullException.ThrowIfNull(log);
        if (adapter.TryGetPlatformHandle() is not IGtkWebViewPlatformHandle handle)
        {
            return null;
        }

        IntPtr webView = handle.WebKitWebView;
        await this._gtk.InvokeAsync(() => this.Register(webView)).ConfigureAwait(true);
        return new WebKitPage(this._gtk, handle, log);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Maps a <c>markpad:</c> address to the https address the server answers: <c>markpad://app/…</c> to
    /// <c>https://app.markpad/…</c> and <c>markpad://resource/…</c> to <c>https://resource.markpad/…</c>.
    /// </summary>
    /// <param name="address">The requested address.</param>
    /// <returns>The https address, or <see langword="null"/> for any other.</returns>
    private static Uri? ServerAddressOf(string? address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out Uri? requested) || requested.Scheme != Scheme)
        {
            return null;
        }

        string host = requested.Host == "app" ? PageAddresses.AppHost : PageAddresses.ResourceHost;
        return requested.Host is "app" or "resource"
            ? new Uri("https://" + host + requested.PathAndQuery)
            : null;
    }

    /// <summary>
    /// Copies a response's content into memory, since WebKit is answered in one call.
    /// </summary>
    /// <param name="content">The content.</param>
    /// <returns>Its bytes.</returns>
    private static byte[] ReadAll(Stream content)
    {
        using (content)
        using (MemoryStream copy = new MemoryStream())
        {
            content.CopyTo(copy);
            return copy.ToArray();
        }
    }

    /// <summary>
    /// Finishes a request with content, or with an empty 404 when there is none.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="content">The bytes.</param>
    /// <param name="contentType">Their media type.</param>
    /// <param name="headers">The headers, as <see cref="PageResourceServer.HeadersFor"/> writes them.</param>
    /// <param name="status">The HTTP status code.</param>
    private static void Finish(IntPtr request, byte[] content, string contentType, string headers, uint status)
    {
        IntPtr bytes = WebKitNative.GBytesNew(content, (UIntPtr)content.Length);
        IntPtr stream = WebKitNative.GMemoryInputStreamNewFromBytes(bytes);
        WebKitNative.GBytesUnref(bytes);
        IntPtr response = WebKitNative.WebkitUriSchemeResponseNew(stream, content.Length);
        GtkNative.GObjectUnref(stream);
        WebKitNative.WebkitUriSchemeResponseSetStatus(response, status, 0);
        WebKitNative.WebkitUriSchemeResponseSetContentType(response, contentType);
        IntPtr list = WebKitNative.SoupMessageHeadersNew(WebKitNative.ResponseHeaders);
        foreach (string line in headers.Split("\r\n", StringSplitOptions.RemoveEmptyEntries))
        {
            int colon = line.IndexOf(':', StringComparison.Ordinal);
            string name = line.Substring(0, colon);
            if (!name.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
            {
                WebKitNative.SoupMessageHeadersAppend(list, name, line.Substring(colon + 1).Trim());
            }
        }

        WebKitNative.WebkitUriSchemeResponseSetHttpHeaders(response, list);
        WebKitNative.WebkitUriSchemeRequestFinishWithResponse(request, response);
        GtkNative.GObjectUnref(response);
    }

    /// <summary>
    /// Registers the scheme with a view's web context, once per context, on GTK's thread: secure, as https is, so the
    /// page's scripts and the Clipboard API work; and under CORS, which module scripts need.
    /// </summary>
    /// <param name="webView">The <c>WebKitWebView</c>.</param>
    private void Register(IntPtr webView)
    {
        IntPtr context = WebKitNative.WebkitWebViewGetContext(webView);
        if (!this._contexts.Add(context))
        {
            return;
        }

        WebKitNative.WebkitWebContextRegisterUriScheme(context, Scheme, this._callback, 0, 0);
        IntPtr security = WebKitNative.WebkitWebContextGetSecurityManager(context);
        WebKitNative.WebkitSecurityManagerRegisterUriSchemeAsSecure(security, Scheme);
        WebKitNative.WebkitSecurityManagerRegisterUriSchemeAsCorsEnabled(security, Scheme);
    }

    /// <summary>
    /// Answers one request, on GTK's thread. The page's files are in memory and images are local files, so the
    /// answer is read at once rather than held across the main loop.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="userData">Unused.</param>
    private void OnSchemeRequest(IntPtr request, IntPtr userData)
    {
        Uri? address = ServerAddressOf(Marshal.PtrToStringUTF8(WebKitNative.WebkitUriSchemeRequestGetUri(request)));
        PageResponse? response = address is null
            ? null
            : this._server.RespondAsync(address).GetAwaiter().GetResult();
        if (response is null)
        {
            Finish(request, [], "text/plain", "Cache-Control: no-cache", 404);
            return;
        }

        Finish(
            request,
            ReadAll(response.Content),
            response.ContentType.Value,
            PageResourceServer.HeadersFor(response),
            200);
    }

    #endregion Private Methods
}
