namespace Markpad.Application.Desktop.Services;

using System;
using Markpad.Adapter.Markdown.Contracts;
using Markpad.Adapter.Settings.Contracts;
using Markpad.Application.Desktop.Pages;

/// <summary>
/// The render options Read mode and Live Preview share, so the two show a document alike (PRD LIVE-6).
/// </summary>
internal static class RenderSettings
{
    /// <summary>
    /// Gets the render options for the settings in effect: remote images load unless the <c>allowRemoteImages</c>
    /// setting is off (PRD GFM-11), and local images are served under the page's image host.
    /// </summary>
    /// <param name="settings">The settings in effect.</param>
    /// <returns>The options.</returns>
    public static RenderOptions For(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new RenderOptions
        {
            AllowRemoteImages = settings.AllowRemoteImages,
            ImageBaseAddress = PageAddresses.ImageBase,
        };
    }

    /// <summary>
    /// Gets the render options for Read mode's page, where the document's own tasks can be ticked (PRD NAV-9).
    /// </summary>
    /// <param name="settings">The settings in effect.</param>
    /// <returns>The options.</returns>
    public static RenderOptions ToRead(AppSettings settings)
    {
        return For(settings) with { EnablesTasks = true };
    }
}
