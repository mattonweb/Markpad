namespace Markpad.Application.Desktop.Pages;

using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Platform;

/// <summary>
/// What the document page's WebView may do: keep its profile in Markpad's folder, load only the page itself, and
/// never open a window (docs/SDD.md section 4.3).
/// </summary>
internal static class PagePolicy
{
    #region Public Methods

    /// <summary>
    /// Applies the policies to a WebView before it starts.
    /// </summary>
    /// <param name="web">The WebView.</param>
    public static void Apply(NativeWebView web)
    {
        ArgumentNullException.ThrowIfNull(web);
        web.EnvironmentRequested += OnEnvironmentRequested;
        web.NavigationStarted += OnNavigationStarted;
        web.NewWindowRequested += OnNewWindowRequested;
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

    #endregion Private Methods
}
