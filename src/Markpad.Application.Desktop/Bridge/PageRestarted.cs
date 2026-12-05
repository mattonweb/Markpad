namespace Markpad.Application.Desktop.Bridge;

/// <summary>
/// The page loaded again after its process ended, and holds no tab: the host sends the selected tab again. The view
/// raises it; the page never sends it.
/// </summary>
internal sealed record PageRestarted : PageMessage;
