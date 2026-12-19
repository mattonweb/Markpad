namespace Markpad.Application.Desktop.Pages;

using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Avalonia.Platform;
using Avalonia.Styling;
using Markpad.Application.Desktop.Bridge;

/// <summary>
/// What Markpad asks of one native WebKitGTK view besides its requests: the print dialog, PDF export, and the light
/// or dark preference its page follows (docs/SDD.md section 4.5). Each runs on GTK's thread.
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed class WebKitPage
{
    /// <summary>
    /// The GTK setting WebKit reads to tell the page whether dark is preferred.
    /// </summary>
    private const string PreferDarkSetting = "gtk-application-prefer-dark-theme";

    /// <summary>
    /// How long a PDF has to be written. A long document with many images takes seconds; WebKit that has not finished
    /// by then never will.
    /// </summary>
    private static readonly TimeSpan PdfTimeout = TimeSpan.FromMinutes(2);

    /// <summary>
    /// The data Markpad's print handlers are connected with, which finds them again to disconnect them.
    /// </summary>
    private static readonly IntPtr HandlerData = new IntPtr(1);

    /// <summary>
    /// Runs the calls on GTK's thread.
    /// </summary>
    private readonly GtkThread _gtk;

    /// <summary>
    /// The native view.
    /// </summary>
    private readonly IGtkWebViewPlatformHandle _view;

    /// <summary>
    /// Logs a PDF the view did not write.
    /// </summary>
    private readonly PageLog _log;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WebKitPage"/> class.
    /// </summary>
    /// <param name="gtk">Runs the calls on GTK's thread.</param>
    /// <param name="view">The native view.</param>
    /// <param name="log">Logs a PDF the view did not write.</param>
    public WebKitPage(GtkThread gtk, IGtkWebViewPlatformHandle view, PageLog log)
    {
        ArgumentNullException.ThrowIfNull(gtk);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(log);
        this._gtk = gtk;
        this._view = view;
        this._log = log;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Tells WebKit whether the page should take its dark styles, as the window does (PRD UI-1). Unlike WebView2,
    /// WebKit has no setting of its own for this: it follows GTK's preference, which Markpad sets to its own theme.
    /// </summary>
    /// <param name="theme">The window's theme, light or dark.</param>
    /// <returns>A task that completes when the preference is set.</returns>
    public Task UseThemeAsync(ThemeVariant theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        byte[] value = new byte[GtkNative.ValueSize];
        BitConverter.TryWriteBytes(value.AsSpan(0, sizeof(long)), GtkNative.BooleanType);
        BitConverter.TryWriteBytes(value.AsSpan(sizeof(long), sizeof(int)), theme == ThemeVariant.Dark ? 1 : 0);
        return this._gtk.InvokeAsync(
            () => GtkNative.GObjectSetProperty(GtkNative.GtkSettingsGetDefault(), PreferDarkSetting, value));
    }

    /// <summary>
    /// Shows GTK's print dialog for the page. The dialog runs on GTK's thread until it closes.
    /// </summary>
    public void ShowPrintDialog()
    {
        IntPtr webView = this._view.WebKitWebView;
        _ = this._gtk.InvokeAsync(() =>
        {
            IntPtr operation = WebKitNative.WebkitPrintOperationNew(webView);
            WebKitNative.WebkitPrintOperationRunDialog(operation, IntPtr.Zero);
            GtkNative.GObjectUnref(operation);
        });
    }

    /// <summary>
    /// Writes the page as PDF, as print media lays it out (PRD EXP-4), on the paper and with the margins the settings
    /// name, through GTK's file printer.
    /// </summary>
    /// <param name="path">The PDF file to write.</param>
    /// <param name="page">The paper and margins.</param>
    /// <returns>Whether the file was written.</returns>
    public async Task<bool> PrintToPdfAsync(string path, PdfPageSetup page)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(page);
        TaskCompletionSource<bool> done = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        string failure = $"WebKitGTK did not finish it within {PdfTimeout.TotalMinutes} minutes.";
        GtkNative.PrintFailedCallback onFailed = (_, error, _) =>
        {
            failure = MessageOf(error);
            done.TrySetResult(false);
        };
        GtkNative.PrintFinishedCallback onFinished = (_, _) => done.TrySetResult(true);
        IntPtr webView = this._view.WebKitWebView;
        IntPtr operation = IntPtr.Zero;
        await this._gtk.InvokeAsync(() => operation = StartPdf(webView, path, page, onFailed, onFinished))
            .ConfigureAwait(true);
        if (operation == IntPtr.Zero)
        {
            this._log.PdfFailed("WebKitGTK could not start printing.");
            return false;
        }

        bool written = await done.Task.WaitAsync(PdfTimeout).ContinueWith(
            static finished => finished.IsCompletedSuccessfully && finished.Result,
            TaskScheduler.Default).ConfigureAwait(true);
        await this._gtk.InvokeAsync(() => Release(operation)).ConfigureAwait(true);
        GC.KeepAlive(onFailed);
        GC.KeepAlive(onFinished);
        if (!written)
        {
            this._log.PdfFailed(failure);
        }

        return written;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Reads the message of the <c>GError</c> a failed print gives: after its domain and code, each 4 bytes.
    /// </summary>
    /// <param name="error">The <c>GError</c>, or zero.</param>
    /// <returns>The message, or a stand-in when there is none.</returns>
    private static string MessageOf(IntPtr error)
    {
        IntPtr message = error == IntPtr.Zero ? IntPtr.Zero : Marshal.ReadIntPtr(error, 8);
        return Marshal.PtrToStringUTF8(message) ?? "WebKitGTK gave no reason.";
    }

    /// <summary>
    /// Finds GTK's file printer, on GTK's thread: the virtual printer that takes PDF. GTK loads its print backends the
    /// first time printers are listed, and WebKit's own search for the printer the settings name does not wait for
    /// them, so it fails the first time; listing them here, and waiting, loads them first. It also finds the printer
    /// by what it is rather than by its name, which GTK translates.
    /// </summary>
    /// <returns>The printer's name, or <see langword="null"/> when there is none.</returns>
    private static string? FindFilePrinter()
    {
        string? name = null;
        GtkNative.PrinterCallback match = (printer, _) =>
        {
            if (GtkNative.GtkPrinterIsVirtual(printer) == 0 || GtkNative.GtkPrinterAcceptsPdf(printer) == 0)
            {
                return 0;
            }

            name = Marshal.PtrToStringUTF8(GtkNative.GtkPrinterGetName(printer));
            return 1;
        };
        GtkNative.GtkEnumeratePrinters(match, IntPtr.Zero, IntPtr.Zero, 1);
        GC.KeepAlive(match);
        return name;
    }

    /// <summary>
    /// Disconnects Markpad's handlers from a print operation, so WebKit cannot call them once they are gone even if it
    /// finishes late, then releases the operation; on GTK's thread.
    /// </summary>
    /// <param name="operation">The print operation.</param>
    private static void Release(IntPtr operation)
    {
        GtkNative.GSignalHandlersDisconnectMatched(
            operation,
            GtkNative.MatchData,
            0,
            0,
            IntPtr.Zero,
            IntPtr.Zero,
            HandlerData);
        GtkNative.GObjectUnref(operation);
    }

    /// <summary>
    /// Starts printing the page to a PDF file through GTK's file printer, on GTK's thread.
    /// </summary>
    /// <param name="webView">The <c>WebKitWebView</c>.</param>
    /// <param name="path">The PDF file to write.</param>
    /// <param name="page">The paper and margins.</param>
    /// <param name="onFailed">Called if printing fails, before <paramref name="onFinished"/>.</param>
    /// <param name="onFinished">Called when printing is done.</param>
    /// <returns>
    /// The print operation, which the caller unreferences once it is done; or none when there is no file printer.
    /// </returns>
    private static IntPtr StartPdf(
        IntPtr webView,
        string path,
        PdfPageSetup page,
        GtkNative.PrintFailedCallback onFailed,
        GtkNative.PrintFinishedCallback onFinished)
    {
        string? printer = FindFilePrinter();
        if (printer is null)
        {
            return IntPtr.Zero;
        }

        IntPtr operation = WebKitNative.WebkitPrintOperationNew(webView);
        IntPtr settings = GtkNative.GtkPrintSettingsNew();
        GtkNative.GtkPrintSettingsSet(settings, "printer", printer);
        GtkNative.GtkPrintSettingsSet(settings, "output-file-format", "pdf");
        GtkNative.GtkPrintSettingsSet(settings, "output-uri", new Uri(path).AbsoluteUri);
        WebKitNative.WebkitPrintOperationSetPrintSettings(operation, settings);
        GtkNative.GObjectUnref(settings);
        IntPtr setup = GtkNative.GtkPageSetupNew();
        IntPtr paper = page.PaperName is { } name
            ? GtkNative.GtkPaperSizeNew(name)
            : GtkNative.GtkPaperSizeNewCustom("custom", "Custom", page.Width, page.Height, GtkNative.Millimetres);
        GtkNative.GtkPageSetupSetPaperSizeAndDefaultMargins(setup, paper);
        GtkNative.GtkPaperSizeFree(paper);
        GtkNative.GtkPageSetupSetTopMargin(setup, page.Margins.Top, GtkNative.Millimetres);
        GtkNative.GtkPageSetupSetBottomMargin(setup, page.Margins.Bottom, GtkNative.Millimetres);
        GtkNative.GtkPageSetupSetLeftMargin(setup, page.Margins.Left, GtkNative.Millimetres);
        GtkNative.GtkPageSetupSetRightMargin(setup, page.Margins.Right, GtkNative.Millimetres);
        WebKitNative.WebkitPrintOperationSetPageSetup(operation, setup);
        GtkNative.GObjectUnref(setup);
        GtkNative.GSignalConnectData(operation, "failed", onFailed, HandlerData, IntPtr.Zero, 0);
        GtkNative.GSignalConnectData(operation, "finished", onFinished, HandlerData, IntPtr.Zero, 0);
        WebKitNative.WebkitPrintOperationPrint(operation);
        return operation;
    }

    #endregion Private Methods
}
