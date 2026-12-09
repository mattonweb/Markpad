namespace Markpad.Application.Desktop.Pages;

using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

/// <summary>
/// The WebKitGTK, GLib and libsoup functions the Linux page channel calls to serve the page from its own URI scheme,
/// which Avalonia's WebView does not offer (docs/SDD.md section 4.5), and to print it. Every argument is a pointer, a
/// number or a string, so the classic declaration needs no unsafe code, which the source-generated one would. The
/// library names are those of WebKitGTK 4.1, which Avalonia's WebView loads on Linux, and of the GLib and libsoup it
/// links.
/// </summary>
[SupportedOSPlatform("linux")]
internal static class WebKitNative
{
    /// <summary>
    /// <c>SOUP_MESSAGE_HEADERS_RESPONSE</c>: the headers are a response's.
    /// </summary>
    public const int ResponseHeaders = 1;

    /// <summary>
    /// WebKitGTK 4.1, the GTK 3 build with libsoup 3.
    /// </summary>
    private const string WebKit = "libwebkit2gtk-4.1.so.0";

    /// <summary>
    /// GLib's base library.
    /// </summary>
    private const string GLib = "libglib-2.0.so.0";

    /// <summary>
    /// GLib's input and output library.
    /// </summary>
    private const string Gio = "libgio-2.0.so.0";

    /// <summary>
    /// libsoup 3, whose header list a response carries.
    /// </summary>
    private const string Soup = "libsoup-3.0.so.0";

    /// <summary>
    /// Called by WebKit, on its main thread, for each request to a registered scheme.
    /// </summary>
    /// <param name="request">The request, which must be finished.</param>
    /// <param name="userData">The data given when the scheme was registered.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void SchemeRequestCallback(IntPtr request, IntPtr userData);

    /// <summary>
    /// Gets the web context a WebKit view belongs to.
    /// </summary>
    /// <param name="webView">The <c>WebKitWebView</c>.</param>
    /// <returns>The <c>WebKitWebContext</c>, owned by WebKit.</returns>
    [DllImport(WebKit, EntryPoint = "webkit_web_view_get_context")]
    public static extern IntPtr WebkitWebViewGetContext(IntPtr webView);

    /// <summary>
    /// Registers a URI scheme with a web context: every request to it calls the callback.
    /// </summary>
    /// <param name="context">The web context.</param>
    /// <param name="scheme">The scheme, without the colon.</param>
    /// <param name="callback">Answers each request.</param>
    /// <param name="userData">Passed to the callback.</param>
    /// <param name="destroy">Frees the user data, or none.</param>
    [DllImport(
        WebKit,
        EntryPoint = "webkit_web_context_register_uri_scheme",
        CharSet = CharSet.Ansi,
        BestFitMapping = false,
        ThrowOnUnmappableChar = true)]
    public static extern void WebkitWebContextRegisterUriScheme(
        IntPtr context,
        string scheme,
        SchemeRequestCallback callback,
        IntPtr userData,
        IntPtr destroy);

    /// <summary>
    /// Gets a web context's security manager.
    /// </summary>
    /// <param name="context">The web context.</param>
    /// <returns>The <c>WebKitSecurityManager</c>, owned by WebKit.</returns>
    [DllImport(WebKit, EntryPoint = "webkit_web_context_get_security_manager")]
    public static extern IntPtr WebkitWebContextGetSecurityManager(IntPtr context);

    /// <summary>
    /// Marks a scheme secure, as https is, so the page's scripts and the Clipboard API work.
    /// </summary>
    /// <param name="manager">The security manager.</param>
    /// <param name="scheme">The scheme.</param>
    [DllImport(
        WebKit,
        EntryPoint = "webkit_security_manager_register_uri_scheme_as_secure",
        CharSet = CharSet.Ansi,
        BestFitMapping = false,
        ThrowOnUnmappableChar = true)]
    public static extern void WebkitSecurityManagerRegisterUriSchemeAsSecure(IntPtr manager, string scheme);

    /// <summary>
    /// Lets a scheme's resources load under CORS, which module scripts need.
    /// </summary>
    /// <param name="manager">The security manager.</param>
    /// <param name="scheme">The scheme.</param>
    [DllImport(
        WebKit,
        EntryPoint = "webkit_security_manager_register_uri_scheme_as_cors_enabled",
        CharSet = CharSet.Ansi,
        BestFitMapping = false,
        ThrowOnUnmappableChar = true)]
    public static extern void WebkitSecurityManagerRegisterUriSchemeAsCorsEnabled(
        IntPtr manager,
        string scheme);

    /// <summary>
    /// Gets the address a scheme request asks for.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The address as a UTF-8 string, owned by the request.</returns>
    [DllImport(WebKit, EntryPoint = "webkit_uri_scheme_request_get_uri")]
    public static extern IntPtr WebkitUriSchemeRequestGetUri(IntPtr request);

    /// <summary>
    /// Makes a response from a stream of known length.
    /// </summary>
    /// <param name="stream">The <c>GInputStream</c>.</param>
    /// <param name="length">Its length in bytes.</param>
    /// <returns>The <c>WebKitURISchemeResponse</c>, which the caller unreferences.</returns>
    [DllImport(WebKit, EntryPoint = "webkit_uri_scheme_response_new")]
    public static extern IntPtr WebkitUriSchemeResponseNew(IntPtr stream, long length);

    /// <summary>
    /// Sets a response's status.
    /// </summary>
    /// <param name="response">The response.</param>
    /// <param name="status">The HTTP status code.</param>
    /// <param name="reason">The reason phrase, or none for the standard one.</param>
    [DllImport(WebKit, EntryPoint = "webkit_uri_scheme_response_set_status")]
    public static extern void WebkitUriSchemeResponseSetStatus(IntPtr response, uint status, IntPtr reason);

    /// <summary>
    /// Sets a response's content type.
    /// </summary>
    /// <param name="response">The response.</param>
    /// <param name="contentType">The media type.</param>
    [DllImport(
        WebKit,
        EntryPoint = "webkit_uri_scheme_response_set_content_type",
        CharSet = CharSet.Ansi,
        BestFitMapping = false,
        ThrowOnUnmappableChar = true)]
    public static extern void WebkitUriSchemeResponseSetContentType(IntPtr response, string contentType);

    /// <summary>
    /// Sets a response's headers, taking the header list.
    /// </summary>
    /// <param name="response">The response.</param>
    /// <param name="headers">The <c>SoupMessageHeaders</c>, which the response then owns.</param>
    [DllImport(WebKit, EntryPoint = "webkit_uri_scheme_response_set_http_headers")]
    public static extern void WebkitUriSchemeResponseSetHttpHeaders(IntPtr response, IntPtr headers);

    /// <summary>
    /// Finishes a scheme request with a response.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="response">The response.</param>
    [DllImport(WebKit, EntryPoint = "webkit_uri_scheme_request_finish_with_response")]
    public static extern void WebkitUriSchemeRequestFinishWithResponse(IntPtr request, IntPtr response);

    /// <summary>
    /// Makes an empty header list.
    /// </summary>
    /// <param name="type">What the headers are for: <see cref="ResponseHeaders"/>.</param>
    /// <returns>The <c>SoupMessageHeaders</c>.</returns>
    [DllImport(Soup, EntryPoint = "soup_message_headers_new")]
    public static extern IntPtr SoupMessageHeadersNew(int type);

    /// <summary>
    /// Adds a header to a header list.
    /// </summary>
    /// <param name="headers">The header list.</param>
    /// <param name="name">The header's name.</param>
    /// <param name="value">Its value.</param>
    [DllImport(
        Soup,
        EntryPoint = "soup_message_headers_append",
        CharSet = CharSet.Ansi,
        BestFitMapping = false,
        ThrowOnUnmappableChar = true)]
    public static extern void SoupMessageHeadersAppend(IntPtr headers, string name, string value);

    /// <summary>
    /// Copies bytes into a reference-counted GLib byte block.
    /// </summary>
    /// <param name="data">The bytes.</param>
    /// <param name="size">How many.</param>
    /// <returns>The <c>GBytes</c>, which the caller unreferences.</returns>
    [DllImport(GLib, EntryPoint = "g_bytes_new")]
    public static extern IntPtr GBytesNew(byte[] data, UIntPtr size);

    /// <summary>
    /// Releases a reference to a byte block.
    /// </summary>
    /// <param name="bytes">The <c>GBytes</c>.</param>
    [DllImport(GLib, EntryPoint = "g_bytes_unref")]
    public static extern void GBytesUnref(IntPtr bytes);

    /// <summary>
    /// Makes an input stream that reads a byte block.
    /// </summary>
    /// <param name="bytes">The <c>GBytes</c>, which the stream references.</param>
    /// <returns>The <c>GInputStream</c>, which the caller unreferences.</returns>
    [DllImport(Gio, EntryPoint = "g_memory_input_stream_new_from_bytes")]
    public static extern IntPtr GMemoryInputStreamNewFromBytes(IntPtr bytes);

    /// <summary>
    /// Makes a print operation for a view's page, which prints as print media lays it out.
    /// </summary>
    /// <param name="webView">The <c>WebKitWebView</c>.</param>
    /// <returns>The <c>WebKitPrintOperation</c>, which the caller unreferences.</returns>
    [DllImport(WebKit, EntryPoint = "webkit_print_operation_new")]
    public static extern IntPtr WebkitPrintOperationNew(IntPtr webView);

    /// <summary>
    /// Shows the print dialog and prints what the user chooses, returning when the dialog closes.
    /// </summary>
    /// <param name="operation">The print operation.</param>
    /// <param name="parent">The dialog's parent <c>GtkWindow</c>, or none.</param>
    /// <returns>Whether the user printed (1) or cancelled (0).</returns>
    [DllImport(WebKit, EntryPoint = "webkit_print_operation_run_dialog")]
    public static extern int WebkitPrintOperationRunDialog(IntPtr operation, IntPtr parent);

    /// <summary>
    /// Sets the printer and output a print operation uses.
    /// </summary>
    /// <param name="operation">The print operation.</param>
    /// <param name="settings">The <c>GtkPrintSettings</c>.</param>
    [DllImport(WebKit, EntryPoint = "webkit_print_operation_set_print_settings")]
    public static extern void WebkitPrintOperationSetPrintSettings(IntPtr operation, IntPtr settings);

    /// <summary>
    /// Sets the paper a print operation lays the page out on.
    /// </summary>
    /// <param name="operation">The print operation.</param>
    /// <param name="setup">The <c>GtkPageSetup</c>.</param>
    [DllImport(WebKit, EntryPoint = "webkit_print_operation_set_page_setup")]
    public static extern void WebkitPrintOperationSetPageSetup(IntPtr operation, IntPtr setup);

    /// <summary>
    /// Prints without a dialog, with the operation's settings; its <c>finished</c> signal says when it is done.
    /// </summary>
    /// <param name="operation">The print operation.</param>
    [DllImport(WebKit, EntryPoint = "webkit_print_operation_print")]
    public static extern void WebkitPrintOperationPrint(IntPtr operation);
}
