namespace Markpad.Application.Desktop.Bridge;

/// <summary>
/// The page's scripts threw an error that nothing caught, or a promise was rejected with nothing to catch it, for
/// Markpad's log (PRD QUAL-4). The page sends the error's kind and frames, never its message, which can quote a value
/// from the document.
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
}
