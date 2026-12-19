namespace Markpad.Application.Desktop.Pages;

using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

/// <summary>
/// The GLib and GTK 3 functions the Linux page channel calls besides WebKit's: to run code on the thread GTK runs on,
/// which Avalonia's WebView keeps apart from the window's, to follow a print operation's signals, to set the page's
/// light or dark preference, and to describe a PDF to print. Every argument is a pointer, a number, a string or a byte
/// array, so the classic declaration needs no unsafe code, which the source-generated one would.
/// </summary>
[SupportedOSPlatform("linux")]
internal static class GtkNative
{
    /// <summary>
    /// <c>G_TYPE_BOOLEAN</c>, the fundamental type number 5 shifted as GLib stores it.
    /// </summary>
    public const long BooleanType = 5 << 2;

    /// <summary>
    /// The size of a <c>GValue</c>: its type, then two 8-byte data slots.
    /// </summary>
    public const int ValueSize = 24;

    /// <summary>
    /// <c>G_SIGNAL_MATCH_DATA</c>: handlers are matched by the data they were connected with.
    /// </summary>
    public const int MatchData = 1 << 4;

    /// <summary>
    /// <c>GTK_UNIT_MM</c>: a length in millimetres.
    /// </summary>
    public const int Millimetres = 3;

    /// <summary>
    /// GLib's base library.
    /// </summary>
    private const string GLib = "libglib-2.0.so.0";

    /// <summary>
    /// GLib's object system.
    /// </summary>
    private const string GObject = "libgobject-2.0.so.0";

    /// <summary>
    /// GTK 3, which WebKitGTK 4.1 is built on.
    /// </summary>
    private const string Gtk = "libgtk-3.so.0";

    /// <summary>
    /// Called once on GTK's thread by <see cref="GMainContextInvoke"/>.
    /// </summary>
    /// <param name="data">The data given with the call.</param>
    /// <returns>0, so it is not called again.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int SourceCallback(IntPtr data);

    /// <summary>
    /// Called by <see cref="GtkEnumeratePrinters"/> for each printer.
    /// </summary>
    /// <param name="printer">The <c>GtkPrinter</c>.</param>
    /// <param name="data">The data given with the call.</param>
    /// <returns>1 to stop listing, 0 to go on.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int PrinterCallback(IntPtr printer, IntPtr data);

    /// <summary>
    /// Handles a print operation's <c>finished</c> signal.
    /// </summary>
    /// <param name="operation">The print operation.</param>
    /// <param name="data">The data given when the handler was connected.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void PrintFinishedCallback(IntPtr operation, IntPtr data);

    /// <summary>
    /// Handles a print operation's <c>failed</c> signal.
    /// </summary>
    /// <param name="operation">The print operation.</param>
    /// <param name="error">The <c>GError</c>, owned by the operation.</param>
    /// <param name="data">The data given when the handler was connected.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void PrintFailedCallback(IntPtr operation, IntPtr error, IntPtr data);

    /// <summary>
    /// Runs a callback on the thread that runs a main context: the default one, which GTK's thread runs.
    /// </summary>
    /// <param name="context">The main context, or none for the default.</param>
    /// <param name="callback">The callback.</param>
    /// <param name="data">Passed to the callback.</param>
    [DllImport(GLib, EntryPoint = "g_main_context_invoke")]
    public static extern void GMainContextInvoke(IntPtr context, SourceCallback callback, IntPtr data);

    /// <summary>
    /// Connects a handler to an object's signal.
    /// </summary>
    /// <param name="instance">The object.</param>
    /// <param name="signal">The signal's name.</param>
    /// <param name="handler">The handler.</param>
    /// <param name="data">Passed to the handler.</param>
    /// <param name="destroy">Frees the data, or none.</param>
    /// <param name="flags">How the handler is called: 0 for before the default handler.</param>
    /// <returns>The handler's identifier.</returns>
    [DllImport(
        GObject,
        EntryPoint = "g_signal_connect_data",
        CharSet = CharSet.Ansi,
        BestFitMapping = false,
        ThrowOnUnmappableChar = true)]
    public static extern UIntPtr GSignalConnectData(
        IntPtr instance,
        string signal,
        Delegate handler,
        IntPtr data,
        IntPtr destroy,
        int flags);

    /// <summary>
    /// Disconnects the handlers of an object's signals that match, here by the data they were connected with.
    /// </summary>
    /// <param name="instance">The object.</param>
    /// <param name="mask">What to match: <see cref="MatchData"/>.</param>
    /// <param name="signal">The signal's identifier, unused here.</param>
    /// <param name="detail">The signal's detail, unused here.</param>
    /// <param name="closure">The closure, unused here.</param>
    /// <param name="function">The handler, unused here.</param>
    /// <param name="data">The data the handlers were connected with.</param>
    /// <returns>How many handlers were disconnected.</returns>
    [DllImport(GObject, EntryPoint = "g_signal_handlers_disconnect_matched")]
    public static extern uint GSignalHandlersDisconnectMatched(
        IntPtr instance,
        int mask,
        uint signal,
        uint detail,
        IntPtr closure,
        IntPtr function,
        IntPtr data);

    /// <summary>
    /// Sets an object's property from a <c>GValue</c>.
    /// </summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The property's name.</param>
    /// <param name="value">The <c>GValue</c>'s bytes, <see cref="ValueSize"/> long.</param>
    [DllImport(
        GObject,
        EntryPoint = "g_object_set_property",
        CharSet = CharSet.Ansi,
        BestFitMapping = false,
        ThrowOnUnmappableChar = true)]
    public static extern void GObjectSetProperty(IntPtr instance, string name, byte[] value);

    /// <summary>
    /// Releases a reference to a GLib object.
    /// </summary>
    /// <param name="instance">The object.</param>
    [DllImport(GObject, EntryPoint = "g_object_unref")]
    public static extern void GObjectUnref(IntPtr instance);

    /// <summary>
    /// Gets GTK's settings for the default screen, which hold the light or dark preference WebKit follows.
    /// </summary>
    /// <returns>The <c>GtkSettings</c>, owned by GTK.</returns>
    [DllImport(Gtk, EntryPoint = "gtk_settings_get_default")]
    public static extern IntPtr GtkSettingsGetDefault();

    /// <summary>
    /// Lists the printers GTK's print backends know, loading the backends first.
    /// </summary>
    /// <param name="callback">Called for each printer.</param>
    /// <param name="data">Passed to the callback.</param>
    /// <param name="destroy">Frees the data, or none.</param>
    /// <param name="wait">1 to return only once every backend has listed its printers.</param>
    [DllImport(Gtk, EntryPoint = "gtk_enumerate_printers")]
    public static extern void GtkEnumeratePrinters(PrinterCallback callback, IntPtr data, IntPtr destroy, int wait);

    /// <summary>
    /// Gets a printer's name.
    /// </summary>
    /// <param name="printer">The <c>GtkPrinter</c>.</param>
    /// <returns>The name as a UTF-8 string, owned by the printer.</returns>
    [DllImport(Gtk, EntryPoint = "gtk_printer_get_name")]
    public static extern IntPtr GtkPrinterGetName(IntPtr printer);

    /// <summary>
    /// Tells whether a printer is virtual, writing a file rather than reaching a device.
    /// </summary>
    /// <param name="printer">The <c>GtkPrinter</c>.</param>
    /// <returns>1 for a virtual printer.</returns>
    [DllImport(Gtk, EntryPoint = "gtk_printer_is_virtual")]
    public static extern int GtkPrinterIsVirtual(IntPtr printer);

    /// <summary>
    /// Tells whether a printer takes PDF.
    /// </summary>
    /// <param name="printer">The <c>GtkPrinter</c>.</param>
    /// <returns>1 when it does.</returns>
    [DllImport(Gtk, EntryPoint = "gtk_printer_accepts_pdf")]
    public static extern int GtkPrinterAcceptsPdf(IntPtr printer);

    /// <summary>
    /// Makes empty print settings.
    /// </summary>
    /// <returns>The <c>GtkPrintSettings</c>, which the caller unreferences.</returns>
    [DllImport(Gtk, EntryPoint = "gtk_print_settings_new")]
    public static extern IntPtr GtkPrintSettingsNew();

    /// <summary>
    /// Sets one print setting.
    /// </summary>
    /// <param name="settings">The print settings.</param>
    /// <param name="key">The setting's key.</param>
    /// <param name="value">Its value.</param>
    [DllImport(
        Gtk,
        EntryPoint = "gtk_print_settings_set",
        CharSet = CharSet.Ansi,
        BestFitMapping = false,
        ThrowOnUnmappableChar = true)]
    public static extern void GtkPrintSettingsSet(IntPtr settings, string key, string value);

    /// <summary>
    /// Makes an empty page setup.
    /// </summary>
    /// <returns>The <c>GtkPageSetup</c>, which the caller unreferences.</returns>
    [DllImport(Gtk, EntryPoint = "gtk_page_setup_new")]
    public static extern IntPtr GtkPageSetupNew();

    /// <summary>
    /// Makes a paper size from its standard name.
    /// </summary>
    /// <param name="name">The PWG name, such as <c>iso_a4</c> or <c>na_letter</c>.</param>
    /// <returns>The <c>GtkPaperSize</c>, which the caller frees.</returns>
    [DllImport(
        Gtk,
        EntryPoint = "gtk_paper_size_new",
        CharSet = CharSet.Ansi,
        BestFitMapping = false,
        ThrowOnUnmappableChar = true)]
    public static extern IntPtr GtkPaperSizeNew(string name);

    /// <summary>
    /// Makes a paper size from its dimensions, for a paper with no standard name.
    /// </summary>
    /// <param name="name">The paper's name, which GTK keys it by.</param>
    /// <param name="displayName">The name a print dialog would show.</param>
    /// <param name="width">The paper's width.</param>
    /// <param name="height">The paper's height.</param>
    /// <param name="unit">The dimensions' unit: <see cref="Millimetres"/>.</param>
    /// <returns>The <c>GtkPaperSize</c>, which the caller frees.</returns>
    [DllImport(
        Gtk,
        EntryPoint = "gtk_paper_size_new_custom",
        CharSet = CharSet.Ansi,
        BestFitMapping = false,
        ThrowOnUnmappableChar = true)]
    public static extern IntPtr GtkPaperSizeNewCustom(
        string name,
        string displayName,
        double width,
        double height,
        int unit);

    /// <summary>
    /// Sets a page setup's paper size, with that size's default margins.
    /// </summary>
    /// <param name="setup">The page setup.</param>
    /// <param name="size">The paper size, which the setup copies.</param>
    [DllImport(Gtk, EntryPoint = "gtk_page_setup_set_paper_size_and_default_margins")]
    public static extern void GtkPageSetupSetPaperSizeAndDefaultMargins(IntPtr setup, IntPtr size);

    /// <summary>
    /// Sets a page setup's top margin.
    /// </summary>
    /// <param name="setup">The page setup.</param>
    /// <param name="margin">The margin.</param>
    /// <param name="unit">The margin's unit: <see cref="Millimetres"/>.</param>
    [DllImport(Gtk, EntryPoint = "gtk_page_setup_set_top_margin")]
    public static extern void GtkPageSetupSetTopMargin(IntPtr setup, double margin, int unit);

    /// <summary>
    /// Sets a page setup's bottom margin.
    /// </summary>
    /// <param name="setup">The page setup.</param>
    /// <param name="margin">The margin.</param>
    /// <param name="unit">The margin's unit: <see cref="Millimetres"/>.</param>
    [DllImport(Gtk, EntryPoint = "gtk_page_setup_set_bottom_margin")]
    public static extern void GtkPageSetupSetBottomMargin(IntPtr setup, double margin, int unit);

    /// <summary>
    /// Sets a page setup's left margin.
    /// </summary>
    /// <param name="setup">The page setup.</param>
    /// <param name="margin">The margin.</param>
    /// <param name="unit">The margin's unit: <see cref="Millimetres"/>.</param>
    [DllImport(Gtk, EntryPoint = "gtk_page_setup_set_left_margin")]
    public static extern void GtkPageSetupSetLeftMargin(IntPtr setup, double margin, int unit);

    /// <summary>
    /// Sets a page setup's right margin.
    /// </summary>
    /// <param name="setup">The page setup.</param>
    /// <param name="margin">The margin.</param>
    /// <param name="unit">The margin's unit: <see cref="Millimetres"/>.</param>
    [DllImport(Gtk, EntryPoint = "gtk_page_setup_set_right_margin")]
    public static extern void GtkPageSetupSetRightMargin(IntPtr setup, double margin, int unit);

    /// <summary>
    /// Frees a paper size.
    /// </summary>
    /// <param name="size">The paper size.</param>
    [DllImport(Gtk, EntryPoint = "gtk_paper_size_free")]
    public static extern void GtkPaperSizeFree(IntPtr size);
}
