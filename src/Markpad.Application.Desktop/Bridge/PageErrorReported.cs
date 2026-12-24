namespace Markpad.Application.Desktop.Bridge;

/// <summary>
/// The page's scripts threw an error, for Markpad's log (PRD QUAL-4): one that nothing caught, a promise rejected with
/// nothing to catch it, or one the page caught and recovered from. The page sends the error's kind and frames, never
/// its message, which can quote a value from the document.
/// </summary>
internal sealed record PageErrorReported : PageMessage
{
    /// <summary>
    /// Gets the error's kind, such as <c>TypeError</c>, or the type of a thrown value that is not an error.
    /// </summary>
    required public string Name { get; init; }

    /// <summary>
    /// Gets where it was thrown and the calls that led there, each <c>at</c> a function and an address in the page's
    /// scripts, innermost first; empty when the page knows none.
    /// </summary>
    required public string[] Frames { get; init; }

    /// <summary>
    /// Gets what the page was doing when it caught the error, such as <c>drawing a diagram</c>, or
    /// <see langword="null"/> for an error nothing caught.
    /// </summary>
    public string? Doing { get; init; }
}
