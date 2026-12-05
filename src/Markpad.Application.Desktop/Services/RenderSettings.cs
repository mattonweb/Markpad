namespace Markpad.Application.Desktop.Services;

using Markpad.Adapter.Markdown.Contracts;
using Markpad.Application.Desktop.Pages;

/// <summary>
/// The render options Read mode and Live Preview share, so the two show a document alike (PRD LIVE-6).
/// </summary>
internal static class RenderSettings
{
    /// <summary>
    /// Gets the render options: remote images load, as PRD open question 3 decided, until the setting arrives in
    /// milestone 8; local images are served under the page's image host.
    /// </summary>
    public static RenderOptions Options { get; } = new RenderOptions
    {
        AllowRemoteImages = true,
        ImageBaseAddress = PageAddresses.ImageBase,
    };
}
